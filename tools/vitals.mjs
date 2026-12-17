// Mobile web vitals for the Welcome, Today, account entry and collection pages (L2-099, L2-168, L2-342).
//   node tools/vitals.mjs            publish the production app, run Lighthouse on Welcome, a seeded Today, Sign in, Sign up and a seeded collection, check the budgets
//   node tools/vitals.mjs --save f   also keep the raw Lighthouse reports
//   node tools/vitals.mjs --report f check an existing report (one report, or an array of runs) against the budgets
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

/** The measured page must be the one named. A redirect to setup or a quiet day is not a Today measurement. */
export function checkPage(report, path) {
  const final = report?.finalDisplayedUrl ?? report?.finalUrl;
  if (!final) return [`The report has no final URL, so ${path} cannot be confirmed`];
  const got = new URL(final).pathname;
  return got === path ? [] : [`The measured page was ${got}, not ${path}`];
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

const answers = {
  about: { name: 'Ada', home: 'kids' },
  children: { children: [{ name: 'Mia', age: 6, interests: ['Swimming'] }] },
  faith: { faith: null },
  location: { place: 'Toronto' },
  driving: { cars: 1, minutes: 30 },
  commitments: {},
};

/** Finishes setup for a synthetic household over HTTP and returns its cookie header, or throws if Today has no picks. */
async function populatedHousehold(base) {
  const opened = await fetch(base + 'api/household', { method: 'POST' });
  const cookie = opened.headers.getSetCookie().map((c) => c.split(';')[0]).find((c) => c.startsWith('__Host-oggio='));
  if (!cookie) throw new Error('No household cookie was issued');
  const headers = { cookie, 'content-type': 'application/json' };
  for (const [key, values] of Object.entries(answers)) {
    const saved = await fetch(`${base}api/steps/${key}`, { method: 'PUT', headers, body: JSON.stringify(values) });
    if (!saved.ok) throw new Error(`Saving ${key} failed with ${saved.status}`);
  }
  const today = await fetch(base + 'api/today', { headers });
  const day = today.ok ? await today.json() : null;
  if (!day?.picks?.length) throw new Error(`Today has no picks (status ${today.status}). It cannot be measured as a populated page.`);
  // Today is measured with its fifteen carousels (L2-151).
  const rows = await (await fetch(base + 'api/today/carousels', { headers })).json();
  if (rows.carousels?.length !== 15) throw new Error(`Today has ${rows.carousels?.length} carousels, not 15.`);
  return { cookie, picks: day.picks.map((p) => p.title) };
}

function lighthouse(url, out, headersFile) {
  const flags = process.platform === 'win32' ? '"--headless=new --no-sandbox"' : '--headless=new --no-sandbox';
  run('npx', ['--yes', `lighthouse@${LIGHTHOUSE}`, url, '--output=json', `--output-path=${out}`, '--only-categories=performance',
    '--form-factor=mobile', '--throttling-method=simulate', '--quiet', `--chrome-flags=${flags}`,
    ...(headersFile ? [`--extra-headers=${headersFile}`] : [])], { env: { ...process.env, CHROME_PATH: chromePath() } });
  return JSON.parse(readFileSync(out, 'utf8'));
}

async function measure() {
  const work = mkdtempSync(join(tmpdir(), 'oggio-vitals-'));
  const wwwroot = join(root, 'backend/src/Oggio.Api/wwwroot');
  const hadWwwroot = existsSync(wwwroot);
  const database = join(work, 'vitals.db');
  let server;
  try {
    if (!hadWwwroot) {
      run('npm', ['run', 'build'], { cwd: join(root, 'frontend') });
      cpSync(join(root, 'frontend/dist/oggio/browser'), wwwroot, { recursive: true });
    }
    // Publish as the Dockerfile does, so the SDK serves Brotli and gzip assets. Its own artifacts folder
    // keeps a manifest naming the temporary wwwroot out of the builds the tests run.
    run('dotnet', ['publish', join(root, 'backend/src/Oggio.Api'), '-c', 'Release', '-o', join(work, 'api'), '--artifacts-path', join(work, 'artifacts'), '--nologo', '-v', 'q']);
    // One verified public listing for today, so the Today run has real picks.
    run('dotnet', ['run', join(here, 'vitals-seed.cs'), database, join(root, 'backend/src/Oggio.Discovery/sources.json')]);
    const port = 4790 + Math.floor(Math.random() * 100);
    server = spawn('dotnet', [join(work, 'api/Oggio.Api.dll')], {
      cwd: join(work, 'api'),
      env: { ...process.env, ASPNETCORE_URLS: `http://127.0.0.1:${port}`, ASPNETCORE_ENVIRONMENT: 'Production', LocalDatabase: database,
        // Fictional, so the account pages show their normal state. Nothing calls Google on a first load.
        Accounts__Google__ClientId: 'vitals.apps.googleusercontent.com', Accounts__Google__ClientSecret: 'fictional',
        // Carousels reach families only where Admin is configured. Fictional too.
        Admin__Owner: 'owner@example.org', Admin__Google__ClientId: 'vitals', Admin__Google__ClientSecret: 'fictional' },
      stdio: 'ignore',
    });
    const base = `http://127.0.0.1:${port}/`;
    for (let i = 0; i < 60; i++) {
      try { if ((await fetch(base + 'health')).ok) break; } catch { /* not up yet */ }
      await delay(500);
      if (i === 59) throw new Error('The production app did not start');
    }
    const household = await populatedHousehold(base);
    const headersFile = join(work, 'headers.json');
    writeFileSync(headersFile, JSON.stringify({ Cookie: household.cookie }));
    const pages = [
      { name: 'Welcome', path: '/', headers: null },
      { name: 'Today', path: '/today', headers: headersFile, picks: household.picks },
      // L2-168: a first visit to the optional account pages.
      { name: 'Sign in', path: '/sign-in', headers: null },
      { name: 'Sign up', path: '/sign-up', headers: null },
      // L2-342: a first visit to a published collection.
      { name: 'Collection', path: '/c/open-swims', headers: null },
    ];
    const runs = Number(process.env.VITALS_RUNS ?? 3);
    const results = [];
    for (const page of pages) {
      const reports = [];
      for (let n = 0; n < runs; n++) reports.push(lighthouse(base.slice(0, -1) + page.path, join(work, `${page.name.replaceAll(' ', '-')}-${n}.json`), page.headers));
      results.push({ ...page, reports });
    }
    const saveAt = process.argv.indexOf('--save');
    if (saveAt > 0) writeFileSync(process.argv[saveAt + 1], JSON.stringify(Object.fromEntries(results.map((r) => [r.name, r.reports]))));
    return results;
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
  let results;
  if (at > 0) {
    const saved = JSON.parse(readFileSync(process.argv[at + 1], 'utf8'));
    const named = Array.isArray(saved) ? { Welcome: saved } : saved;
    results = Object.entries(named).map(([name, reports]) => ({ name, path: { Today: '/today', 'Sign in': '/sign-in', 'Sign up': '/sign-up', Collection: '/c/open-swims' }[name] ?? '/', reports: Array.isArray(reports) ? reports : [reports] }));
  } else results = await measure();
  let failed = false;
  for (const page of results) {
    const report = median(page.reports);
    const result = evaluate(report);
    const problems = [...result.failures, ...page.reports.flatMap((r) => checkPage(r, page.path))];
    console.log(`\n== ${page.name} (${page.path})${page.picks ? ' · picks: ' + page.picks.join(', ') : ''}`);
    console.log(summary(report, result));
    if (problems.length) {
      failed = true;
      console.error([...new Set(problems)].map((f) => `- ${page.name}: ${f}`).join('\n'));
    }
  }
  if (failed) process.exit(1);
}
