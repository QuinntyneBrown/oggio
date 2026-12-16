// API response time on an isolated host (L2-097).
//   node tools/latency.mjs            publish the API, seed 50 feeds of 500 synthetic listings, time 200 warm requests per path
//   node tools/latency.mjs --report f check saved samples ({ today: [ms…], forecast: […], step: […], plan: […] })
// The host is a published build with its own temporary SQLite file on this machine and synthetic households.
// It never contacts or benchmarks a deployed environment. A hosted SQL run needs an authorised, isolated one.
import { execFileSync, spawn, spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { arch, cpus, platform, tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';

export const budgets = {
  today: { label: 'GET /api/today', limit: 300 },
  forecast: { label: 'GET /api/forecast?days=30', limit: 800 },
  step: { label: 'PUT /api/steps/about', limit: 200 },
  plan: { label: 'PUT /api/commitments/{id}', limit: 200 },
};
export const SAMPLES = 200;

/** Nearest-rank percentile: the smallest value with at least p of the samples at or below it. */
export function percentile(samples, p) {
  const sorted = [...samples].sort((a, b) => a - b);
  return sorted[Math.max(0, Math.ceil(sorted.length * p) - 1)];
}

/** Each path needs exactly 200 successful samples and a p95 within its budget. */
export function evaluate(results) {
  const rows = [];
  const failures = [];
  for (const [key, { label, limit }] of Object.entries(budgets)) {
    const samples = results?.[key];
    if (!Array.isArray(samples) || samples.length !== SAMPLES || !samples.every((v) => typeof v === 'number' && v >= 0)) {
      failures.push(`${label}: expected ${SAMPLES} successful samples, got ${Array.isArray(samples) ? samples.length : 'none'}`);
      rows.push({ key, label, limit, count: samples?.length ?? 0, p95: null, ok: false });
      continue;
    }
    const p95 = percentile(samples, 0.95);
    const ok = p95 <= limit;
    if (!ok) failures.push(`${label}: p95 ${p95.toFixed(1)} ms is over the ${limit} ms budget`);
    rows.push({ key, label, limit, count: samples.length, p95, max: Math.max(...samples), ok });
  }
  return { rows, failures };
}

export function summary(result, environment) {
  const lines = [];
  if (environment) lines.push(`Environment: ${environment}`);
  lines.push('| Path | Samples | p95 | Max | Budget | Result |', '|---|---|---|---|---|---|');
  for (const r of result.rows)
    lines.push(`| \`${r.label}\` | ${r.count} | ${r.p95 == null ? 'n/a' : r.p95.toFixed(1) + ' ms'} | ${r.max == null ? 'n/a' : r.max.toFixed(1) + ' ms'} | ${r.limit} ms | ${r.ok ? 'Within budget' : 'FAIL'} |`);
  return lines.join('\n');
}

const here = dirname(fileURLToPath(import.meta.url));
const root = join(here, '..');
const run = (cmd, args, options = {}) => {
  const result = spawnSync(cmd, args, { stdio: 'inherit', shell: process.platform === 'win32' && cmd === 'npm', ...options });
  if (result.status !== 0) throw new Error(`${cmd} ${args.join(' ')} failed`);
};

const answers = {
  about: { name: 'Ada', home: 'kids' },
  children: { children: [{ name: 'Mia', age: 6, interests: ['Swimming'] }] },
  faith: { faith: null }, location: { place: 'Toronto' }, driving: { cars: 1, minutes: 30 }, commitments: {},
};

async function household(base) {
  const opened = await fetch(base + 'api/household', { method: 'POST' });
  const cookie = opened.headers.getSetCookie().map((c) => c.split(';')[0]).find((c) => c.startsWith('__Host-oggio='));
  if (!cookie) throw new Error('No household cookie was issued');
  const headers = { cookie, 'content-type': 'application/json' };
  for (const [key, values] of Object.entries(answers)) {
    const saved = await fetch(`${base}api/steps/${key}`, { method: 'PUT', headers, body: JSON.stringify(values) });
    if (!saved.ok) throw new Error(`Saving ${key} failed with ${saved.status}`);
  }
  const plan = { name: 'Swim 0', day: 'Monday', start: '10:00', end: '11:00', who: 'Everyone', where: 'Pool 0' };
  const created = await fetch(base + 'api/commitments', { method: 'POST', headers, body: JSON.stringify(plan) });
  if (created.status !== 201) throw new Error(`Creating the plan failed with ${created.status}`);
  const { id } = await created.json();
  return { headers, id, writes: 0 };
}

// One timed request. Anything but the expected status fails the run: a rejection, a retry or a 429 is never sampled.
async function timed(url, init, expect, check) {
  const start = performance.now();
  const response = await fetch(url, init);
  const body = await response.text();
  const ms = performance.now() - start;
  if (response.status !== expect) throw new Error(`${init.method ?? 'GET'} ${url} returned ${response.status}, not ${expect}`);
  check?.(JSON.parse(body));
  return ms;
}

async function measure() {
  const work = mkdtempSync(join(tmpdir(), 'oggio-latency-'));
  let server;
  try {
    run('dotnet', ['publish', join(root, 'backend/src/Oggio.Api'), '-c', 'Release', '-o', join(work, 'api'), '--nologo', '-v', 'q']);
    const database = join(work, 'latency.db');
    run('dotnet', ['run', join(here, 'latency-seed.cs'), database, join(work, 'api/sources.json')]);
    mkdirSync(join(work, 'web'));
    const port = 4890 + Math.floor(Math.random() * 100);
    server = spawn('dotnet', [join(work, 'api/Oggio.Api.dll')], {
      cwd: join(work, 'api'), stdio: 'ignore',
      env: { ...process.env, ASPNETCORE_URLS: `http://127.0.0.1:${port}`, ASPNETCORE_ENVIRONMENT: 'Production', ASPNETCORE_WEBROOT: join(work, 'web'), LocalDatabase: database },
    });
    const base = `http://127.0.0.1:${port}/`;
    for (let i = 0; ; i++) {
      try { if ((await fetch(base + 'health')).ok) break; } catch { /* not up yet */ }
      if (i === 60) throw new Error('The API did not start');
      await delay(500);
    }
    // The production limits stay on, so spread the 200 samples of each path over ten synthetic households (the creation limit), each staying under its 60 writes and 120 reads a minute.
    const families = [];
    for (let i = 0; i < 10; i++) families.push(await household(base));
    const per = SAMPLES / families.length;
    const warm = 2;
    const results = { today: [], forecast: [], step: [], plan: [] };
    const paths = {
      today: (f) => timed(base + 'api/today', { headers: f.headers }, 200, (day) => { if (!day.picks?.length) throw new Error('Today has no picks'); }),
      forecast: (f) => timed(base + 'api/forecast?days=30', { headers: f.headers }, 200, (days) => { if (days.length !== 30) throw new Error('The forecast is not 30 days'); }),
      step: async (f, n) => {
        const name = 'Ada' + letters(n);
        const ms = await timed(base + 'api/steps/about', { method: 'PUT', headers: f.headers, body: JSON.stringify({ name, home: 'kids' }) }, 200,
          (j) => { if (j.next !== 'children' || Object.keys(j).length !== 1) throw new Error('Unexpected setup reply'); });
        // Verify persistence outside the timed PUT.
        const state = await (await fetch(base + 'api/household', { headers: f.headers })).json();
        if (state.steps.find((s) => s.key === 'name').values[0] !== name) throw new Error('The group was not saved');
        return ms;
      },
      plan: (f, n) => timed(`${base}api/commitments/${f.id}`, { method: 'PUT', headers: f.headers, body: JSON.stringify({ name: 'Swim ' + letters(n), day: 'Monday', start: '10:00', end: '11:00', who: 'Everyone', where: 'Pool ' + letters(n) }) }, 200,
        (p) => { if (p.name !== 'Swim ' + letters(n)) throw new Error('The plan was not saved'); }),
    };
    for (const [key, request] of Object.entries(paths)) {
      let n = 0;
      for (const f of families) for (let i = 0; i < warm; i++) await request(f, n++); // Warm-up: not sampled.
      for (const f of families) for (let i = 0; i < per; i++) results[key].push(await request(f, n++));
    }
    // Edits persisted: every household holds its last plan, once.
    for (const f of families) {
      const plans = await (await fetch(base + 'api/commitments', { headers: f.headers })).json();
      if (plans.length !== 1) throw new Error('A plan write added or lost a plan');
    }
    return results;
  } finally {
    if (server && server.exitCode === null) {
      const exited = new Promise((resolve) => server.once('exit', resolve));
      server.kill();
      await Promise.race([exited, delay(5000)]);
    }
    try { rmSync(work, { recursive: true, force: true, maxRetries: 5 }); } catch { /* cleared by the OS later */ }
  }
}

const letters = (n) => String.fromCharCode(97 + (n % 26), 97 + (Math.floor(n / 26) % 26), 97 + (Math.floor(n / 676) % 26));

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const at = process.argv.indexOf('--report');
  const results = at > 0 ? JSON.parse(readFileSync(process.argv[at + 1], 'utf8')) : await measure();
  const save = process.argv.indexOf('--save');
  if (save > 0) writeFileSync(process.argv[save + 1], JSON.stringify(results));
  const revision = execFileSync('git', ['rev-parse', '--short', 'HEAD'], { cwd: root, encoding: 'utf8' }).trim();
  const environment = `isolated local host, published Release build, SQLite file, ${platform()} ${arch()}, ${cpus()[0]?.model.trim()}, revision ${revision}`;
  const result = evaluate(results);
  console.log(summary(result, environment));
  if (result.failures.length) {
    console.error(result.failures.map((f) => '- ' + f).join('\n'));
    process.exitCode = 1;
  }
}
