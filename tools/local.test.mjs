// Unit Test: the local launcher is developer tooling, not product behaviour.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { once } from 'node:events';
import {
  closeSync, copyFileSync, existsSync, mkdirSync, mkdtempSync, openSync, readFileSync, realpathSync, rmSync,
} from 'node:fs';
import { createServer } from 'node:net';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';

const root = dirname(import.meta.dirname);
const windows = process.platform === 'win32';

// Use the actual launchers, npm install, .NET builds and headed browser, but
// never stop the developer's checkout or open their household database.
function copyCheckout(dir) {
  const files = execFileSync('git', ['ls-files', '-z', 'frontend', 'backend', 'docs/design-system/tokens'],
    { cwd: root, encoding: 'utf8' }).split('\0').filter(Boolean);
  // The family app shows the two policies, which live at the top of the repository.
  files.push('PRIVACY.md', 'TERMS.md');
  files.push('global.json', 'start', 'stop', 'start.cmd', 'stop.cmd', 'tools/local.mjs', 'tools/stop-windows.ps1');
  for (const file of files) {
    const path = join(dir, file);
    mkdirSync(dirname(path), { recursive: true });
    copyFileSync(join(root, file), path);
  }
}

function run(dir, action, powershell = false) {
  const file = join(dir, '.oggio', action + '.log');
  const log = openSync(file, 'w');
  const options = {
    cwd: dir,
    env: { ...process.env, LocalDatabase: join(dir, '.oggio', 'test.db') },
    stdio: ['ignore', log, 'inherit'],
  };
  const wrapper = '.\\' + action + '.cmd';
  try {
    if (!windows) execFileSync('./' + action, options);
    else if (powershell) execFileSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', wrapper], options);
    else execFileSync('cmd.exe', ['/d', '/c', wrapper], options);
  } finally {
    closeSync(log);
  }
  return readFileSync(file, 'utf8');
}

function processes(dir) {
  const lines = windows
    ? execFileSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command',
        'Get-CimInstance Win32_Process | ForEach-Object { "$($_.ProcessId) $($_.CommandLine)" }'],
        { encoding: 'utf8', maxBuffer: 16 * 1024 * 1024 })
    : execFileSync('ps', ['-ww', '-U', String(process.getuid()), '-o', 'pid=,command='], { encoding: 'utf8' });
  const rows = lines.split('\n').filter((line) => line.includes(dir) && !line.includes('--type='));
  return ['Oggio.Api.dll', 'Oggio.Discovery.dll', '--proxy-config', 'local.mjs', '--user-data-dir='].map(
    (part) => rows.filter((line) => line.includes(part)).map((line) => parseInt(line, 10)),
  );
}

// Restarts reuse the port. Make each probe establish a fresh connection.
function probe(url) {
  return fetch(url, { headers: { Connection: 'close' }, signal: AbortSignal.timeout(5000) });
}

test('start, restart and stop one checkout with spaces and occupied ports', async (t) => {
  const parent = realpathSync.native(mkdtempSync(join(tmpdir(), 'Oggio launch ')));
  t.after(() => rmSync(parent, { recursive: true, force: true, maxRetries: 5 }));
  // Exercise an 8.3 parent alias where supported, retaining spaces in the
  // checkout name. Restart and stop through the full path.
  const short = windows ? execFileSync('cmd.exe', ['/d', '/c', 'for %I in (.) do @echo %~fsI'],
    { cwd: parent, encoding: 'utf8' }).trim() : parent;
  const dir = join(parent, 'Oggio checkout');
  copyCheckout(dir);
  mkdirSync(join(dir, '.oggio'));
  for (const port of [4200, 5080]) {
    const listener = createServer((socket) => socket.destroy());
    try {
      listener.listen(port, '127.0.0.1');
      await once(listener, 'listening');
      listener.unref();
      t.after(() => listener.close());
    } catch (error) {
      if (error.code !== 'EADDRINUSE') throw error;
    }
  }

  let previous = [];
  let api, web;
  try {
    for (const restart of [false, true]) {
      const output = run(restart ? dir : join(short, 'Oggio checkout'), 'start', restart);
      const urls = output.match(/Oggio is running at (http:\/\/localhost:\d+) \(API (http:\/\/127\.0\.0\.1:\d+)\)/);
      assert.ok(urls, output);
      [, web, api] = urls;
      assert.notEqual(new URL(web).port, '4200');
      assert.notEqual(new URL(api).port, '5080');
      assert.equal(await (await probe(api + '/health')).text(), 'Healthy');
      assert.match(await (await probe(web)).text(), /<og-root/);
      assert.equal((await probe(web + '/api/household')).status, 401);
      const current = processes(dir);
      assert.deepEqual(current.map((ids) => ids.length), [1, 1, 1, 1, 1]);
      assert.ok(current.flat().every((id) => !previous.includes(id)));
      previous = current.flat();
    }
  } catch (error) {
    for (const name of ['start', 'api', 'calendars', 'frontend', 'browser']) {
      const file = join(dir, '.oggio', name + '.log');
      if (existsSync(file)) t.diagnostic(readFileSync(file, 'utf8').slice(-3000));
    }
    throw error;
  } finally {
    run(dir, 'stop', true);
  }
  assert.deepEqual(processes(dir).flat(), []);
  await assert.rejects(probe(web));
  await assert.rejects(probe(api + '/health'));
  run(dir, 'stop');
});
