// Mobile web vitals for the Welcome page (L2-099).
//   node tools/vitals.mjs            publish the production app, run Lighthouse on it, check the budgets
//   node tools/vitals.mjs --save f   also keep the Lighthouse JSON report
//   node tools/vitals.mjs --report f check an existing Lighthouse JSON report against the budgets
// Lighthouse is pinned and fetched with npx, so it adds nothing to the app's lockfiles.
import { spawn, spawnSync } from 'node:child_process';
import { cpSync, existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

export const LIGHTHOUSE = '13.8.0';
export const budgets = {
  'largest-contentful-paint': { label: 'LCP', limit: 2500, unit: 'ms' },
  'cumulative-layout-shift': { label: 'CLS', limit: 0.1, unit: '' },
  'total-blocking-time': { label: 'TBT', limit: 200, unit: 'ms' },
};

/** Compares a Lighthouse report with the budgets. A missing metric or an over-budget value fails. */
export function evaluate(report) {
  const rows = [];
  const failures = [];
  if (report?.runtimeError) failures.push(`Lighthouse reported an error: ${report.runtimeError.code ?? 'unknown'}`);
  for (const [id, { label, limit, unit }] of Object.entries(budgets)) {
    const value = report?.audits?.[id]?.numericValue;
    if (typeof value !== 'number' || Number.isNaN(value)) {
      failures.push(`${label} is missing from the report`);
      rows.push({ id, label, limit, unit, value: null, ok: false });
      continue;
    }
    const ok = value <= limit;
    if (!ok) failures.push(`${label} ${round(value)}${unit} is over the ${limit}${unit} budget`);
    rows.push({ id, label, limit, unit, value, ok });
  }
  return { rows, failures };
}

/** Lighthouse varies run to run. Judge the median of several runs of each metric. */
export function median(reports) {
  const merged = JSON.parse(JSON.stringify(reports[0] ?? {}));
  merged.audits ??= {};
  for (const id of Object.keys(budgets)) {
    const values = reports.map((r) => r?.audits?.[id]?.numericValue).filter((v) => typeof v === 'number' && !Number.isNaN(v));
    // A run that lacks the metric counts as missing, so a flaky run cannot hide behind the others.
    if (values.length !== reports.length) { delete merged.audits[id]; continue; }
    values.sort((a, b) => a - b);
    merged.audits[id] = { ...merged.audits[id], numericValue: values[Math.floor(values.length / 2)] };
  }
  merged.runs = reports.map((r) => Object.fromEntries(Object.keys(budgets).map((id) => [id, r?.audits?.[id]?.numericValue])));
  return merged;
}

const round = (n) => (n < 1 ? Math.round(n * 1000) / 1000 : Math.round(n));

export function summary(report, result) {
  const settings = report?.configSettings ?? {};
  const lines = [
    `Lighthouse ${report?.lighthouseVersion ?? '?'} · ${report?.environment?.hostUserAgent ?? ''}`,
    `Route ${report?.requestedUrl ?? '?'} · ${settings.formFactor ?? '?'} · throttling ${settings.throttlingMethod ?? '?'}` +
      ` (rtt ${settings.throttling?.rttMs}, ${settings.throttling?.throughputKbps} kbps, cpu x${settings.throttling?.cpuSlowdownMultiplier})`,
  ];
  if (report?.runs) lines.push(`Median of ${report.runs.length} runs · LCP ` + report.runs.map((r) => round(r['largest-contentful-paint'])).join(', ') + ' ms');
  for (const r of result.rows) lines.push(`${r.ok ? 'PASS' : 'FAIL'} ${r.label} ${r.value == null ? 'missing' : round(r.value) + r.unit} (budget ${r.limit}${r.unit})`);
  return lines.join('\n');
}

const here = dirname(fileURLToPath(import.meta.url));
const root = dirname(here);

function run(command, args, options = {}) {
  const r = spawnSync(command, args, { stdio: 'inherit', shell: process.platform === 'win32' && (command === 'npm' || command === 'npx'), ...options });
  if (r.status !== 0) throw new Error(`${command} ${args.join(' ')} failed`);
}

function chromePath() {
  if (process.env.CHROME_PATH) return process.env.CHROME_PATH;
  // Use the browser Playwright already installed for the end-to-end tests.
  const { chromium } = createRequire(join(root, 'frontend/package.json'))('@playwright/test');
  return chromium.executablePath();
}

async function measure() {
  const work = mkdtempSync(join(tmpdir(), 'oggio-vitals-'));
  const wwwroot = join(root, 'backend/src/Oggio.Api/wwwroot');
  const hadWwwroot = existsSync(wwwroot);
  let server;
  try {
    if (!hadWwwroot) {
      run('npm', ['run', 'build'], { cwd: join(root, 'frontend') });
      cpSync(join(root, 'frontend/dist/oggio/browser'), wwwroot, { recursive: true });
    }
    // Publish as the Dockerfile does, so the SDK serves Brotli and gzip assets.
    run('dotnet', ['publish', join(root, 'backend/src/Oggio.Api'), '-c', 'Release', '-o', join(work, 'api'), '--nologo', '-v', 'q']);
    const port = 4790 + Math.floor(Math.random() * 100);
    server = spawn('dotnet', [join(work, 'api/Oggio.Api.dll')], {
      cwd: join(work, 'api'),
      env: { ...process.env, ASPNETCORE_URLS: `http://127.0.0.1:${port}`, ASPNETCORE_ENVIRONMENT: 'Production', LocalDatabase: join(work, 'vitals.db') },
      stdio: 'ignore',
    });
    const url = `http://127.0.0.1:${port}/`;
    for (let i = 0; i < 60; i++) {
      try { if ((await fetch(url + 'health')).ok) break; } catch { /* not up yet */ }
      await delay(500);
      if (i === 59) throw new Error('The production app did not start');
    }
    const runs = Number(process.env.VITALS_RUNS ?? 3);
    const reports = [];
    for (let n = 0; n < runs; n++) {
      const out = join(work, `report-${n}.json`);
      run('npx', ['--yes', `lighthouse@${LIGHTHOUSE}`, url, '--output=json', `--output-path=${out}`, '--only-categories=performance',
        '--form-factor=mobile', '--throttling-method=simulate', '--quiet', `--chrome-flags=${process.platform === 'win32' ? '"--headless=new --no-sandbox"' : '--headless=new --no-sandbox'}`],
        { env: { ...process.env, CHROME_PATH: chromePath() } });
      reports.push(JSON.parse(readFileSync(out, 'utf8')));
    }
    const saveAt = process.argv.indexOf('--save');
    if (saveAt > 0) writeFileSync(process.argv[saveAt + 1], JSON.stringify(reports));
    return median(reports);
  } finally {
    if (server && server.exitCode === null) {
      const exited = new Promise((resolve) => server.once('exit', resolve));
      server.kill();
      await Promise.race([exited, delay(5000)]);
    }
    if (!hadWwwroot) rmSync(wwwroot, { recursive: true, force: true });
    // A leftover temp folder is not a failed measurement.
    try { rmSync(work, { recursive: true, force: true, maxRetries: 5 }); } catch { /* cleared by the OS later */ }
  }
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const at = process.argv.indexOf('--report');
  const report = at > 0 ? JSON.parse(readFileSync(process.argv[at + 1], 'utf8')) : await measure();
  const result = evaluate(report);
  console.log(summary(report, result));
  if (result.failures.length) {
    console.error(result.failures.map((f) => `- ${f}`).join('\n'));
    process.exit(1);
  }
}
