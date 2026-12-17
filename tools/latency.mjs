// API response time on an isolated host (L2-097, L2-323).
//   node tools/latency.mjs            publish the API, seed 50 feeds of 500 synthetic listings, time 200 warm requests per path
//   node tools/latency.mjs --report f check saved samples ({ today: [ms…], forecast: […], … })
//   --sql uses a disposable SQL Server on loopback. --browser verifies the built family app after timing.
// No deployed endpoint or database connection string is accepted.
import { randomBytes } from 'node:crypto';
import { createInterface } from 'node:readline';
import { execFileSync, spawn, spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { arch, cpus, platform, tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';

export const budgets = {
  today: { label: 'GET /api/today', limit: 300 },
  forecast: { label: 'GET /api/forecast?days=30', limit: 800 },
  similarFirst: { label: 'GET /api/events/{event}/recommendations first visitor', limit: 500 },
  similarAgain: { label: 'GET /api/events/{event}/recommendations repeated visitor', limit: 50 },
  similarFamily: { label: 'GET /api/events/{event}/recommendations household', limit: 1000 },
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
    if (!Array.isArray(samples) || samples.length !== SAMPLES || !samples.every((v) => Number.isFinite(v) && v >= 0)) {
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

async function setup(base, headers, groups) {
  for (const [key, values] of Object.entries(groups)) {
    const saved = await fetch(`${base}api/steps/${key}`, { method: 'PUT', headers, body: JSON.stringify(values) });
    if (!saved.ok) throw new Error(`Saving ${key} failed with ${saved.status}`);
  }
}

async function household(base) {
  const opened = await fetch(base + 'api/household', { method: 'POST' });
  const cookie = opened.headers.getSetCookie().map((c) => c.split(';')[0]).find((c) => c.startsWith('__Host-oggio='));
  if (!cookie) throw new Error('No household cookie was issued');
  const headers = { cookie, 'content-type': 'application/json' };
  await setup(base, headers, answers);
  const plan = { name: 'Swim 0', day: 'Monday', start: '10:00', end: '11:00', who: 'Everyone', where: 'Pool 0' };
  const created = await fetch(base + 'api/commitments', { method: 'POST', headers, body: JSON.stringify(plan) });
  if (created.status !== 201) throw new Error(`Creating the plan failed with ${created.status}`);
  const { id } = await created.json();
  return { headers, id, writes: 0 };
}

// The short ID of enough upcoming events for every visitor to open a different one.
async function events(base) {
  const [area] = await (await fetch(base + 'api/events/areas')).json();
  const found = await (await fetch(base + 'api/events?area=' + area.key)).json();
  const ids = found.events.flatMap((event) => event.times.map((time) => time[2])).slice(0, SAMPLES + 50);
  if (ids.length !== SAMPLES + 50) throw new Error('Too few events to open');
  return ids;
}

// One timed request. Anything but the expected status fails the run: a rejection, a retry or a 429 is never sampled.
async function timed(url, init, expect, check) {
  const response = await fetch(url, init);
  const body = await response.text();
  if (response.status !== expect) throw new Error(`${init.method ?? 'GET'} ${url} returned ${response.status}, not ${expect}`);
  check?.(JSON.parse(body));
}

const browser = process.argv.includes('--browser');
const sql = process.argv.includes('--sql');

function connection() {
  if (!sql) return '';
  const password = process.env.OGGIO_LATENCY_PASSWORD;
  if (!/^Ci-[a-f0-9]{32}$/.test(password)) throw new Error('Expected the disposable SQL Server password');
  return `Server=127.0.0.1,1433;Database=Latency${randomBytes(16).toString('hex')};User Id=sa;Password=${password};TrustServerCertificate=True`;
}

// Only the child process logs ASP.NET Core's completion events. Never forward raw request logs.
function observe(server) {
  let address;
  const events = [];
  createInterface({ input: server.stdout }).on('line', line => {
    if (!line.startsWith('{')) return;
    const { Category, EventId, State } = JSON.parse(line);
    if (Category === 'Microsoft.Hosting.Lifetime' && EventId === 14) address = State.address;
    if (Category === 'Microsoft.AspNetCore.Hosting.Diagnostics' && EventId === 2)
      events.push(State);
  });
  async function wait(read) {
    for (let i = 0; i < 300; i++) {
      if (server.exitCode !== null) throw new Error('Published server stopped');
      if (read()) return read();
      await delay(50);
    }
    throw new Error('Missing server event');
  }
  return {
    address: () => wait(() => address),
    // Drain the completion queue up through a unique health request before switching paths.
    async drain(base) {
      const marker = '?' + randomBytes(8).toString('hex');
      if (!(await fetch(base + 'health' + marker)).ok) throw new Error('Health check failed');
      await wait(() => events.find(e => e.Path === '/health' && e.QueryString === marker));
      return events.splice(0);
    },
  };
}

export function durations(events, label) {
  const [method, path] = label.split(' ');
  const samples = events.filter(e => e.Method === method &&
    (path.endsWith('{id}') ? /^\/api\/commitments\/[^/]+$/.test(e.Path) :
      path.includes('{event}') ? /^\/api\/events\/[0-9a-f]{16}\/recommendations$/.test(e.Path) : e.Path + e.QueryString === path));
  if (samples.some(e => e.StatusCode !== 200)) throw new Error('Unsuccessful server event for ' + label);
  return samples.map(e => e.ElapsedMilliseconds);
}

async function measure() {
  const target = connection();
  const work = mkdtempSync(join(tmpdir(), 'oggio-latency-'));
  let server;
  try {
    run('dotnet', ['publish', join(root, 'backend/src/Oggio.Api'), '-c', 'Release', '-o', join(work, 'api'), '--nologo', '-v', 'q']);
    const database = join(work, 'latency.db');
    run('dotnet', ['run', join(here, 'latency-seed.cs'), '--', sql ? '--sql' : database, join(work, 'api/sources.json')],
      { env: { ...process.env, OGGIO_LATENCY_SQL: target } });
    mkdirSync(join(work, 'web'));
    server = spawn('dotnet', [join(work, 'api/Oggio.Api.dll')], {
      cwd: join(work, 'api'), stdio: ['ignore', 'pipe', 'ignore'],
      env: {
        PATH: process.env.PATH, HOME: work, DOTNET_ROOT: process.env.DOTNET_ROOT, SystemRoot: process.env.SystemRoot,
        ASPNETCORE_URLS: 'http://127.0.0.1:0', ASPNETCORE_ENVIRONMENT: 'Production',
        ASPNETCORE_WEBROOT: browser ? join(root, 'frontend/dist/oggio/browser') : join(work, 'web'),
        ConnectionStrings__Sql: target, LocalDatabase: database,
        Logging__Console__FormatterName: 'json', Logging__LogLevel__Default: 'Warning',
        'Logging__Console__LogLevel__Microsoft.AspNetCore.Hosting.Diagnostics': 'Information',
        'Logging__Console__LogLevel__Microsoft.Hosting.Lifetime': 'Information',
      },
    });
    const observer = observe(server);
    const base = await observer.address() + '/';
    if (!/^http:\/\/127\.0\.0\.1:\d+\/$/.test(base)) throw new Error('Expected loopback Kestrel');
    // The production limits stay on, so spread the 200 samples of each path over ten synthetic households (the creation limit), each staying under its 60 writes and 120 reads a minute.
    const families = [];
    for (let i = 0; i < 10; i++) families.push(await household(base));
    const per = SAMPLES / families.length;
    const warm = 2;
    const results = {};
    const ids = await events(base);
    // The event page limit is per address, so each visitor has its own.
    const suggestions = (id, n, headers) =>
      timed(`${base}api/events/${id}/recommendations`, { headers: { ...headers, 'x-forwarded-for': `10.0.${n >> 8}.${n & 255}` } }, 200, (answer) => { if (answer.items.length !== 15) throw new Error('Expected 15 suggestions'); });
    const paths = {
      today: (f) => timed(base + 'api/today', { headers: f.headers }, 200, (day) => { if (!day.picks?.length) throw new Error('Today has no picks'); }),
      forecast: (f) => timed(base + 'api/forecast?days=30', { headers: f.headers }, 200, (days) => { if (days.length !== 30) throw new Error('The forecast is not 30 days'); }),
      similarFirst: (f, n) => suggestions(ids[n], n),
      similarAgain: (f, n) => suggestions(ids[n % families.length], n),
      // Before "step", which returns each household to setup.
      similarFamily: (f, n) => suggestions(ids[n], n, f.headers),
      step: async (f, n) => {
        const name = 'Ada' + letters(n);
        await timed(base + 'api/steps/about', { method: 'PUT', headers: f.headers, body: JSON.stringify({ name, home: 'kids' }) }, 200,
          (j) => { if (j.next !== 'children' || Object.keys(j).length !== 1) throw new Error('Unexpected setup reply'); });
        // Verify persistence outside the timed PUT.
        const state = await (await fetch(base + 'api/household', { headers: f.headers })).json();
        if (state.steps.find((s) => s.key === 'name').values[0] !== name) throw new Error('The group was not saved');
      },
      plan: (f, n) => timed(`${base}api/commitments/${f.id}`, { method: 'PUT', headers: f.headers, body: JSON.stringify({ name: 'Swim ' + letters(n), day: 'Monday', start: '10:00', end: '11:00', who: 'Everyone', where: 'Pool ' + letters(n) }) }, 200,
        (p) => { if (p.name !== 'Swim ' + letters(n)) throw new Error('The plan was not saved'); }),
    };
    for (const [key, request] of Object.entries(paths)) {
      let n = 0;
      for (const f of families) for (let i = 0; i < warm; i++) await request(f, n++); // Warm-up: not sampled.
      await observer.drain(base);
      for (const f of families) for (let i = 0; i < per; i++) await request(f, n++);
      results[key] = durations(await observer.drain(base), budgets[key].label);
      if (results[key].length !== SAMPLES) throw new Error(`Expected ${SAMPLES} server timings for ${key}, got ${results[key].length}`);
      console.log(key, results[key].length);
    }
    // Edits persisted: every household holds its last plan, once.
    for (const f of families) {
      const plans = await (await fetch(base + 'api/commitments', { headers: f.headers })).json();
      if (plans.length !== 1) throw new Error('A plan write added or lost a plan');
    }
    if (browser) {
      // PUT about returns the setup cursor to Children. Finish the remaining steps without rewriting the measured name.
      const { about, ...remaining } = answers;
      await setup(base, families[0].headers, remaining);
      run('npm', ['run', 'e2e', '--', '-c', 'e2e/latency.config.ts'], {
        cwd: join(root, 'frontend'),
        env: { ...process.env, OGGIO_LATENCY_PORT: new URL(base).port, OGGIO_LATENCY_COOKIE: families[0].headers.cookie.slice('__Host-oggio='.length) },
      });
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
  const revision = execFileSync('git', ['rev-parse', 'HEAD'], { cwd: root, encoding: 'utf8' }).trim();
  const environment = at > 0 ? undefined : `isolated host, published Release build, ASP.NET Core server durations, ${sql ? "SQL Server 2025" : "SQLite file"}, ${platform()} ${arch()}, ${cpus()[0]?.model.trim()}, revision ${revision}`;
  const result = evaluate(results);
  console.log(summary(result, environment));
  if (result.failures.length) {
    console.error(result.failures.map((f) => '- ' + f).join('\n'));
    process.exitCode = 1;
  }
}
