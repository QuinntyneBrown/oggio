import { execFileSync, spawn } from 'node:child_process';
import { createHash } from 'node:crypto';
import { appendFileSync, existsSync, mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { availableParallelism, totalmem } from 'node:os';
import { join, resolve } from 'node:path';
import { npmAuditPassed, nugetFindings } from './audit.mjs';
import { affected, alwaysRun, browserInputs, fingerprint, inputs, journeys, matches, slots } from './checks.mjs';

const root = resolve(import.meta.dirname, '..');
const web = join(root, 'frontend');
const api = join(root, 'backend');
const cache = join(root, '.cache/ci');
const started = Date.now();
const env = {
  ...process.env,
  NG_CLI_ANALYTICS: 'false',
  DOTNET_CLI_TELEMETRY_OPTOUT: '1',
  // Each worker starts its own jsdom. More workers cost more than they save.
  VITEST_MAX_WORKERS: process.env.VITEST_MAX_WORKERS ?? String(Math.max(1, Math.min(4, availableParallelism() >> 1))),
};
const seconds = (from) => ((Date.now() - from) / 1000).toFixed(1) + ' s';

// With a log, hold the output so that parallel checks stay readable.
function run(bin, args, cwd, log) {
  return new Promise((done, fail) => {
    const child = spawn(bin, args, { cwd, env, stdio: log ? ['ignore', 'pipe', 'pipe'] : 'inherit' });
    for (const stream of [child.stdout, child.stderr]) stream?.on('data', (data) => log.push(data));
    child.on('error', fail);
    child.on('close', (code) => (code === 0 ? done() : fail(Error([bin, ...args].join(' ') + ' failed'))));
  });
}
const node = (args, cwd, log) => run(process.execPath, args, cwd, log);
// npm is a batch file on Windows. Only fixed arguments may pass through cmd.exe.
const npm = (args, log) =>
  process.platform === 'win32'
    ? run('cmd.exe', ['/d', '/c', 'npm.cmd', ...args], web, log)
    : run('npm', args, web, log);
const playwright = (args, log) => node(['node_modules/@playwright/test/cli.js', ...args], web, log);
const git = (...args) =>
  execFileSync('git', args, { cwd: root, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024, stdio: ['ignore', 'pipe', 'ignore'] });
const paths = (...args) => git(...args, '-z').split('\0').filter(Boolean);

async function all(tasks) {
  // Let every check report before failing.
  const failed = (await Promise.allSettled(tasks)).find((result) => result.status === 'rejected');
  if (failed) throw failed.reason;
}

// L2-095: high or critical advisories in either lockfile fail verification.
// A report that cannot be produced or parsed fails the check instead of passing as clean.
async function audit() {
  await run('dotnet', ['restore', '--locked-mode'], api);
  // An unavailable report exits non-zero; a malformed report fails parsing.
  let nugetReport;
  try {
    nugetReport = execFileSync('dotnet',
      ['list', 'package', '--vulnerable', '--include-transitive', '--format', 'json'],
      { cwd: api, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  } catch {
    throw Error('The vulnerable package report was unavailable');
  }
  const findings = nugetFindings(nugetReport);
  for (const finding of findings)
    console.error(`✗ ${finding.severity} NuGet advisory in ${finding.id} ${finding.version}` +
      ` (${finding.transitive ? 'transitive' : 'direct'}, ${finding.project}) ${finding.advisory}`);
  if (findings.length) throw Error(`${findings.length} high or critical NuGet ${findings.length === 1 ? 'advisory' : 'advisories'}`);
  let npmReport;
  try {
    // On Windows npm is a script, which only a shell can start.
    npmReport = execFileSync('npm', ['audit', '--audit-level=high', '--json'],
      { cwd: web, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024, stdio: ['ignore', 'pipe', 'inherit'],
        shell: process.platform === 'win32' });
  } catch (error) {
    // npm exits 1 for findings and for an unavailable audit. Only the JSON report
    // distinguishes them: an error document has no vulnerabilities section and
    // fails the check below instead of passing as clean.
    if (error.status !== 1 || !error.stdout) throw Error('npm audit did not produce a report');
    npmReport = error.stdout;
  }
  try {
    if (npmAuditPassed(npmReport)) return;
  } catch {
    throw Error('npm audit did not produce a usable report');
  }
  // Show the same actionable summary npm prints for the findings.
  console.error(execFileSync('npm', ['audit', '--audit-level=high'], { cwd: web, encoding: 'utf8' }));
  throw Error('npm audit found a high or critical vulnerability');
}

const stages = {
  audit,
  // L2-106: unknown or missing acceptance headers and untraced implemented requirements fail.
  // The journey tracker must repeat the register's counts and claim 100% only for finished work.
  async trace(log) {
    await node(['tools/trace.mjs', '--check'], root, log);
    await node(['tools/tracker.mjs', '--check'], root, log);
  },
  async families(log) {
    for (const file of ['ingest', 'deploy', 'load']) await node(['--check', `tools/${file}.mjs`], root, log);
    const tests = readdirSync(join(root, 'tools/families')).filter((file) => file.endsWith('.test.mjs'));
    await node(['--test', 'tools/ci.test.mjs', 'tools/release.test.mjs', 'tools/designs-check.test.mjs', 'tools/trace.test.mjs', 'tools/tracker.test.mjs', 'tools/vitals.test.mjs', 'tools/pipeline.test.mjs', 'tools/markup.test.mjs', 'tools/latency.test.mjs', 'tools/csp.test.mjs', ...tests.map((file) => 'tools/families/' + file)], root, log);
  },
  // Both files pack Oggio.Cli into the same obj folders, so they run one at a time.
  tool: (log) => node(['--test', '--test-concurrency=1', 'tools/og-tool.test.mjs', 'tools/install-og.test.mjs'], root, log),
  async backend() {
    await run('dotnet', ['restore', '--locked-mode'], api);
    await run('dotnet', ['build', '-c', 'Release', '--no-restore'], api);
    await run('dotnet', ['test', '-c', 'Release', '--no-build', '--settings', 'coverage.runsettings',
      '--collect:XPlat Code Coverage'], api);
  },
  async install() {
    // Reuse node_modules when it was installed from this exact lockfile.
    const stamp = join(web, 'node_modules/.ci-lock-hash');
    const hash = createHash('sha256').update(readFileSync(join(web, 'package-lock.json'))).digest('hex');
    if (existsSync(stamp) && readFileSync(stamp, 'utf8').trim() === hash) {
      console.log('node_modules matches package-lock.json; skipping npm ci');
      return;
    }
    await npm(['ci', '--prefer-offline', '--no-audit', '--no-fund']);
    writeFileSync(stamp, hash + '\n');
  },
  build: () => all(['build', 'build:admin', 'build:calendars'].map((name) => npm(['run', name]))),
  check: () => all([npm(['run', 'lint']), unitTests(undefined, ['--', '--coverage'])]),
  browsers: () => playwright(['install', 'chromium', '--only-shell']),
  e2e: (_, args = []) => playwright(['test', ...args]),
};

async function unitTests(log, args = []) {
  await fastChecks.unit(log, args);
  await fastChecks['unit-admin'](log, args);
}

const fastChecks = {
  audit: () => audit(),
  trace: (log) => stages.trace(log),
  async backend(log) {
    await run('dotnet', ['restore', '--locked-mode'], api, log);
    await run('dotnet', ['build', '-c', 'Release', '--no-restore', '--nologo'], api, log);
    // The scale tests repeat requests hundreds of times and judge speed only with OGGIO_PERF=1.
    await run('dotnet', ['test', '-c', 'Release', '--no-build', '--nologo', '--filter', 'Category!=Scale'], api, log);
  },
  families: stages.families,
  tool: stages.tool,
  lint: (log) =>
    all([
      node(['node_modules/eslint/bin/eslint.js', '--cache', '--cache-location', join(cache, 'eslint'), 'projects', 'e2e'], web, log),
      node(['node_modules/typescript/bin/tsc', '-p', 'e2e'], web, log),
    ]),
  unit: (log, args = []) => npm(['test', ...args], log),
  'unit-admin': (log, args = []) => npm(['run', 'test:admin', ...args], log),
  build: (log) => npm(['run', 'build'], log),
  'build-admin': (log) => npm(['run', 'build:admin'], log),
  calendars: (log) => npm(['run', 'build:calendars'], log),
};

async function full() {
  const timed = async (name, work) => {
    const at = Date.now();
    const log = [];
    let passed = false;
    try {
      await work(log);
      passed = true;
    } finally {
      if (log.length) process.stdout.write(Buffer.concat(log));
      console.log(`${passed ? '✓' : '✗'} ${name} in ${seconds(at)}, ${seconds(started)} after the start`);
    }
  };
  // Observe every check now, so that a failure waits for the rest to report.
  const checks = [];
  const start = (name, work) => {
    const check = timed(name, work);
    check.catch(() => {});
    checks.push(check);
    return check;
  };
  const backend = start('Backend', stages.backend);
  start('Traceability', stages.trace);
  start('Families', stages.families);
  // Packing builds the projects the backend check builds, so wait for it.
  backend.then(() => start('Packed tool', stages.tool), () => {});
  try {
    await start('Install', stages.install);
    const browsers = start('Chromium download', stages.browsers);
    const build = start('Build', stages.build);
    const frontend = start('Frontend', stages.check);
    await all([browsers, build]);
    // Browsers time out when they compete with the unit tests for memory.
    await Promise.allSettled([frontend]);
    start('Chromium', () => stages.e2e());
    // The live hosts use the backend's Release output, which coverage rewrites during its tests.
    // The two suites share a results folder and the test host's build, so run them in turn.
    await backend;
    await Promise.allSettled([start('Family journeys', (log) => playwright(['test', '-c', 'e2e/live.config.ts'], log))]);
    await Promise.allSettled([start('Admin journeys', (log) => playwright(['test', '-c', 'e2e/admin-local.config.ts'], log))]);
  } catch {
    // A failed prerequisite is already in the list and stops only the checks that need it.
  }
  await all(checks);
  console.log('Total finished in ' + seconds(started));
}

function clean() {
  for (const path of ['node_modules', 'dist', '.angular', 'coverage']) rmSync(join(web, path), { recursive: true, force: true });
  rmSync(cache, { recursive: true, force: true });
  for (const group of ['src', 'tests']) {
    for (const project of readdirSync(join(api, group))) {
      for (const path of ['bin', 'obj', 'TestResults']) rmSync(join(api, group, project, path), { recursive: true, force: true });
    }
  }
}

// Null means the starting commit is unknown, so every check must run.
function changes(base, exact) {
  try {
    // GitHub supplies an exact commit and a shallow history without a merge base.
    const from = exact ? base : git('merge-base', base, 'HEAD').trim();
    return [...new Set([...paths('diff', '--name-only', '--no-renames', from),
      ...paths('ls-files', '--others', '--exclude-standard')])];
  } catch {
    return null;
  }
}
function plan(base, exact = false) {
  const files = changes(base, exact);
  return files ? { ...affected(files), files } : { names: Object.keys(inputs), full: 'an unknown base commit', files: [] };
}

// Runs at most this many heavy checks at once, in the order given.
function limiter(limit) {
  const waiting = [];
  let running = 0;
  const next = () => {
    if (running >= limit || !waiting.length) return;
    running++;
    waiting.shift()();
  };
  return async (work) => {
    await new Promise((ready) => (waiting.push(ready), next()));
    try {
      return await work();
    } finally {
      running--;
      next();
    }
  };
}

// The default run is for any computer, so it leaves the complete browser suite, the dependency
// audit, the calendar build and coverage to GitHub and ./ci full.
async function local(base, { essential }) {
  const work = plan(base);
  if (work.full) console.log(`Running every local check because of ${work.full}.`);
  const edited = work.files.filter((file) => /^frontend\/e2e\/specs\/.+\.spec\.ts$/.test(file) && existsSync(join(root, file)));
  const specs = [...new Set([...(essential ? journeys(work.names, work.files) : []), ...edited])].sort();
  const wanted = new Set(work.names.filter((name) => fastChecks[name]));
  if (essential) {
    wanted.delete('calendars');
    if (!work.files.some((file) => matches(file, inputs.audit))) wanted.delete('audit');
  }
  // Browser specs need a build that matches these files. An edited spec can also open the calendars.
  if (specs.length) wanted.add('build').add('e2e');
  if (specs.some((file) => file.includes('/admin-'))) wanted.add('build-admin');
  if (edited.length) wanted.add('calendars');
  const names = [...wanted];
  if (names.some((name) => ['lint', 'unit', 'unit-admin', 'build', 'build-admin', 'calendars', 'e2e'].includes(name))) await stages.install();
  mkdirSync(cache, { recursive: true });
  const files = paths('ls-files', '--cached', '--others', '--exclude-standard');
  const context = [process.version, process.platform, process.arch, execFileSync('dotnet', ['--version'], { cwd: api, encoding: 'utf8' }).trim()];

  async function verify(name) {
    const at = Date.now();
    const stamp = join(cache, name);
    const settings = name === 'e2e' ? [...context, ...specs] : context;
    const patterns = name === 'e2e' ? browserInputs : inputs[name];
    const key = fingerprint(root, files, name, settings, patterns);
    // The browser tests also need the matching build output.
    const outputs = { build: ['oggio'], 'build-admin': ['admin'], calendars: ['calendars'] }[name] ?? [];
    const markers = outputs.map((output) => join(web, 'dist', output, '.ci-hash'));
    const saved = (file) => existsSync(file) && readFileSync(file, 'utf8') === key;
    if (!alwaysRun.includes(name) && saved(stamp) && markers.every(saved)) return console.log(`✓ ${name} unchanged`);
    const log = [];
    try {
      await (name === 'e2e' ? browse(log) : fastChecks[name](log));
    } catch (error) {
      console.error(`✗ ${name} failed after ${seconds(at)}\n${Buffer.concat(log)}`);
      throw error;
    }
    // Do not save a result if an input changed during the check.
    const now = paths('ls-files', '--cached', '--others', '--exclude-standard');
    if (fingerprint(root, now, name, settings, patterns) === key) {
      for (const marker of markers) writeFileSync(marker, key);
      writeFileSync(stamp, key);
    }
    console.log(`✓ ${name} in ${seconds(at)}`);
  }
  async function browse(log) {
    await playwright(['install', 'chromium', '--only-shell'], log);
    await playwright(['test', ...specs.map((file) => file.slice('frontend/e2e/'.length))], log);
  }
  const limited = limiter(slots(availableParallelism(), totalmem()));
  const check = (name) => limited(() => verify(name));
  // Audit always restores the locked solution. A second, concurrent restore can
  // collide with it when both populate a cold NuGet cache on Windows.
  async function dependenciesAndBackend() {
    if (names.includes('audit')) await check('audit');
    if (names.includes('backend')) await check('backend');
  }
  const independent = names.filter((name) => !['audit', 'backend', 'e2e'].includes(name));
  await all([...independent.map(check), dependenciesAndBackend()]);
  // Browsers time out when they compete with other checks for memory.
  if (specs.length) await verify('e2e');
  console.log(`${essential ? 'Essential' : 'Fast'} checks finished in ${seconds(started)}`);
  if (work.names.includes('e2e')) console.log('GitHub runs the complete browser suite on your pull request. To run it here, use ./ci full.');
}

const [command = 'essential', ...args] = process.argv.slice(2);
const base = args[0] ?? 'origin/main';
try {
  if (command === 'essential') await local(base, { essential: true });
  else if (command === 'full' || command === 'all') await full();
  else if (command === '--clean') {
    clean();
    await local('origin/main', { essential: true });
  } else if (command === 'fast') await local(base, { essential: false });
  else if (command === 'affected') {
    const work = plan(base, true);
    const lines = Object.keys(inputs).map((name) => `${name}=${work.names.includes(name)}\n`).join('') +
      `image=${work.image ?? true}\n`;
    process.stdout.write(lines);
    if (process.env.GITHUB_OUTPUT) appendFileSync(process.env.GITHUB_OUTPUT, lines);
  } else if (Object.hasOwn(stages, command)) await stages[command](undefined, args);
  else {
    console.error('Use ./ci [essential|fast|full|--clean|affected|' + Object.keys(stages).join('|') + ']');
    process.exitCode = 2;
  }
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
}
