import { execFileSync, spawn } from 'node:child_process';
import { createHash } from 'node:crypto';
import { once } from 'node:events';
import {
  closeSync,
  existsSync,
  mkdirSync,
  openSync,
  readFileSync,
  readlinkSync,
  realpathSync,
  symlinkSync,
  unlinkSync,
  writeFileSync,
} from 'node:fs';
import { createRequire } from 'node:module';
import { createServer } from 'node:net';
import { dirname, join, resolve } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';

// cmd.exe can preserve an 8.3 path that PowerShell expands. Use the same
// spelling for the lock, process arguments and browser profile in both shells.
const launcher = realpathSync.native(import.meta.filename);
const root = dirname(dirname(launcher));
const web = join(root, 'frontend');
const api = join(root, 'backend/src/Oggio.Api');
const discovery = join(root, 'backend/src/Oggio.Discovery');
const calendarJob = join(discovery, 'bin/Debug/net10.0/Oggio.Discovery.dll');
const runtime = join(root, '.oggio');
const profile = join(runtime, 'chrome');
const proxy = join(runtime, 'proxy.json');
const windows = process.platform === 'win32';
const sdk = join(root, '.dotnet', windows ? 'dotnet.exe' : 'dotnet');
const dotnet = existsSync(sdk) ? sdk : 'dotnet';
const stopCommand = windows ? '.\\stop.cmd' : './stop';
const chrome = chromePath();
const requireWeb = createRequire(join(web, 'package.json'));
const action = process.argv[2];
const shutdown = new AbortController();
process.chdir(root);
process.env.NG_CLI_ANALYTICS = 'false';
if (process.env.LocalDatabase) process.env.LocalDatabase = resolve(process.env.LocalDatabase);
mkdirSync(runtime, { recursive: true, mode: 0o700 });

// Identify even manually started servers by command AND checkout, never by port.
function instances() {
  const lines = execFileSync('ps', ['-ww', '-U', String(process.getuid()), '-o', 'pid=,command='], {
    encoding: 'utf8',
    maxBuffer: 16 * 1024 * 1024,
  }).split('\n');
  const found = [];
  const browsers = [];
  for (const line of lines) {
    const match = line.trim().match(/^(\d+)\s+(.+)$/);
    if (!match) continue;
    const [, id, command] = match;
    if (
      command.includes(' --user-data-dir=' + profile + ' ') &&
      /^\/.*\/(?:Google Chrome(?: for Testing)?|chrome|chromium) --/.test(command) &&
      !command.includes(' --type=')
    ) {
      browsers.push(Number(id));
      continue;
    }
    if (command.includes('/node ' + launcher + ' browser http://localhost:')) {
      found.push(Number(id));
      continue;
    }
    const angular =
      /^ng serve oggio(?: |$)/.test(command) ||
      command.startsWith(
        process.execPath + ' ' + join(web, 'node_modules/@angular/cli/bin/ng.js') + ' serve oggio ',
      );
    const backend =
      command.startsWith(dotnet + ' ' + join(api, 'bin/Debug/net10.0/Oggio.Api.dll') + ' ') ||
      (command.startsWith(api + '/bin/') && /\/Oggio\.Api(?: |$)/.test(command)) ||
      /^(?:\S*\/)?dotnet (?:.*\/)?Oggio\.Api\.dll(?: |$)/.test(command);
    // Leave independently launched one-off refreshes alone.
    const calendars = command.endsWith(' ' + calendarJob + ' --watch');
    if (!angular && !backend && !calendars) continue;
    let cwd;
    try {
      cwd =
        process.platform === 'linux'
          ? readlinkSync('/proc/' + id + '/cwd')
          : execFileSync('lsof', ['-a', '-p', id, '-d', 'cwd', '-Fn'], { encoding: 'utf8' })
              .split('\n')
              .find((s) => s.startsWith('n'))
              ?.slice(1);
    } catch (error) {
      if (error.code === 'ENOENT' && process.platform !== 'linux') throw error;
      continue;
    }
    if (cwd === (angular ? web : calendars ? discovery : api)) found.push(Number(id));
  }
  return { services: found, browsers };
}

function signal(pid, name) {
  try {
    process.kill(pid, name);
  } catch (error) {
    if (error.code !== 'ESRCH') throw error;
  }
}

async function stop() {
  if (windows) {
    const script = readFileSync(join(root, 'tools/stop-windows.ps1'), 'utf8');
    execFileSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', script], {
      cwd: root,
      windowsHide: true,
      stdio: 'inherit',
    });
    return;
  }
  // Let Playwright close the profile cleanly. Also recover an orphaned browser.
  const { services, browsers } = instances();
  const owned = new Set([...services, ...browsers]);
  for (const pid of services) signal(pid, 'SIGTERM');
  for (let i = 0; i < 35; i++) {
    const current = instances();
    if (!current.services.length && !current.browsers.length) return;
    if (i === 10) for (const pid of current.browsers) if (owned.has(pid)) signal(pid, 'SIGTERM');
    if (i === 25) {
      for (const pid of [...current.services, ...current.browsers])
        if (owned.has(pid)) signal(pid, 'SIGKILL');
    }
    await delay(150);
  }
  throw Error('Some Oggio processes are still running. Check .oggio/ logs.');
}

// Probe both loopback addresses. A wildcard bind can miss an IPv4 listener.
async function available(port) {
  for (const host of ['127.0.0.1', '::1']) {
    const server = createServer();
    try {
      await new Promise((ok, fail) => server.once('error', fail).listen(port, host, ok));
      await new Promise((ok) => server.close(ok));
    } catch (error) {
      if (host === '::1' && ['EADDRNOTAVAIL', 'EAFNOSUPPORT'].includes(error.code)) continue;
      if (['EADDRINUSE', 'EACCES'].includes(error.code)) return false;
      throw error;
    }
  }
  return true;
}

async function freePort(first) {
  for (let port = first; port <= 65535; port++) {
    if (await available(port)) return port;
  }
  throw Error('No available port');
}

function launch(name, bin, args, cwd, ipc = false) {
  shutdown.signal.throwIfAborted();
  const log = openSync(join(runtime, name + '.log'), 'w', 0o600);
  const child = spawn(bin, args, {
    cwd,
    detached: true,
    windowsHide: true,
    stdio: ['ignore', log, log, ...(ipc ? ['ipc'] : [])],
    env: {
      ...process.env,
      ASPNETCORE_ENVIRONMENT: 'Development',
      DOTNET_ENVIRONMENT: 'Development',
    },
  });
  closeSync(log);
  child.on('error', (error) => {
    child.failure = error;
  });
  child.unref();
  return child;
}

async function ready(child, name, check) {
  for (let i = 0; i < 240; i++) {
    shutdown.signal.throwIfAborted();
    if (child.failure) throw child.failure;
    if (child.exitCode !== null || child.signalCode) break;
    if (await check()) return;
    await delay(250);
  }
  throw Error(name + ' failed to start. See .oggio/' + name + '.log');
}

async function responds(url, expected) {
  try {
    const res = await fetch(url, { signal: AbortSignal.timeout(1000) });
    return res.ok && (await res.text()).includes(expected);
  } catch {
    return false;
  }
}

async function start() {
  if (
    !existsSync(join(web, 'node_modules/@angular/cli/bin/ng.js')) ||
    !existsSync(join(web, 'node_modules/@playwright/test/package.json'))
  ) {
    const options = { cwd: web, stdio: 'inherit' };
    if (windows) execFileSync('cmd.exe', ['/d', '/c', 'npm.cmd', 'ci'], options);
    else execFileSync('npm', ['ci'], options);
  }
  const { chromium } = requireWeb('@playwright/test');
  if (!chrome && !existsSync(chromium.executablePath())) {
    execFileSync(
      process.execPath,
      [join(web, 'node_modules/playwright/cli.js'), 'install', 'chromium', '--no-shell'],
      { cwd: web, stdio: 'inherit' },
    );
  }
  console.log('Building Oggio and starting local services…');
  execFileSync(dotnet, ['build', api, '--nologo', '-v:q'], { stdio: 'inherit' });
  execFileSync(dotnet, ['build', discovery, '--nologo', '-v:q'], { stdio: 'inherit' });
  const target = 'http://127.0.0.1:' + (await freePort(5080));
  const backend = launch(
    'api',
    dotnet,
    [join(api, 'bin/Debug/net10.0/Oggio.Api.dll'), '--urls', target, '--LocalCalendarRefresh', 'true'],
    api,
  );
  await ready(backend, 'api', () => responds(target + '/health', 'Healthy'));
  // Migrations have completed. Never hold up the app while waiting for distant publishers.
  const calendars = launch('calendars', dotnet, [calendarJob, '--watch'], discovery);
  const port = await freePort(4200);
  const url = 'http://localhost:' + port;
  writeFileSync(
    proxy,
    JSON.stringify({ '/api/**': { target }, '/toronto-v1.json': { target }, '/calendars/**': { target } }),
  );
  const frontend = launch(
    'frontend',
    process.execPath,
    [
      join(web, 'node_modules/@angular/cli/bin/ng.js'),
      'serve',
      'oggio',
      '--port',
      String(port),
      '--proxy-config',
      proxy,
    ],
    web,
  );
  await ready(frontend, 'frontend', () => responds(url, '<og-root'));
  if (calendars.failure || calendars.exitCode !== null || calendars.signalCode) {
    console.warn('Calendar refresh stopped. See .oggio/calendars.log for details.');
  } else {
    console.log('Refreshing due public calendars in the background. See .oggio/calendars.log.');
  }
  const browser = launch(
    'browser',
    process.execPath,
    [launcher, 'browser', url],
    root,
    true,
  );
  let loaded = false;
  browser.once('message', () => {
    loaded = true;
  });
  await ready(browser, 'browser', () => loaded);
  browser.disconnect();
  console.log('Oggio is running at ' + url + ' (API ' + target + '). Run ' + stopCommand + ' to close it.');
}

function chromePath() {
  if (windows) {
    return [process.env.ProgramFiles, process.env['ProgramFiles(x86)'], process.env.LOCALAPPDATA]
      .filter(Boolean)
      .map((dir) => join(dir, 'Google/Chrome/Application/chrome.exe'))
      .find(existsSync);
  }
  const path = process.platform === 'darwin'
    ? '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'
    : '/usr/bin/google-chrome';
  return existsSync(path) ? path : undefined;
}

async function browser() {
  const { chromium } = requireWeb('@playwright/test');
  const context = await chromium.launchPersistentContext(profile, {
    executablePath: chrome,
    headless: false,
    viewport: null,
    handleSIGTERM: false,
    chromiumSandbox: true,
  });
  process.once('SIGTERM', () => context.close());
  const page = context.pages()[0] ?? (await context.newPage());
  await Promise.all([
    // A fresh profile reaches Welcome with the same 401 that FamilyClient.restore handles.
    page.waitForResponse(
      (r) => r.url().endsWith('/api/household') && (r.ok() || r.status() === 401),
    ),
    page.goto(process.argv[3]),
  ]);
  await page.locator('og-root h1').first().waitFor();
  await page.bringToFront();
  process.send('ready');
}

// Only one start or stop at a time per checkout. Windows releases a named
// pipe on exit, even after a crash, without requiring symlink privileges.
async function acquireLock() {
  if (windows) {
    const key = createHash('sha256').update(root.toLowerCase()).digest('hex');
    const pipe = '\\\\.\\pipe\\oggio-' + key;
    for (;;) {
      const server = createServer((socket) => socket.destroy());
      try {
        server.listen(pipe);
        await once(server, 'listening');
        return () => server.close();
      } catch (error) {
        if (error.code !== 'EADDRINUSE') throw error;
        await delay(200);
      }
    }
  }
  const lock = join(runtime, 'lock');
  for (;;) {
    try {
      symlinkSync(String(process.pid), lock);
      return () => unlinkSync(lock);
    } catch (error) {
      if (error.code !== 'EEXIST') throw error;
      try {
        const pid = readlinkSync(lock);
        if (!/^\d+$/.test(pid)) {
          unlinkSync(lock);
          continue;
        }
        const cmd = execFileSync('ps', ['-ww', '-p', pid, '-o', 'command='], {
          encoding: 'utf8',
          stdio: ['ignore', 'pipe', 'ignore'],
        });
        if (!/tools\/local\.mjs (start|stop)\s*$/.test(cmd)) unlinkSync(lock);
      } catch (e) {
        if (e.status === 1) {
          unlinkSync(lock);
          continue;
        }
        if (e.code === 'ENOENT') continue;
        throw e;
      }
      await delay(200);
    }
  }
}

if (action === 'browser') {
  await browser();
} else {
  if (!['start', 'stop'].includes(action)) throw Error('Use start or stop');
  const release = await acquireLock();
  const cancel = () => shutdown.abort(Error('Local startup cancelled.'));
  process.once('SIGINT', cancel);
  process.once('SIGTERM', cancel);
  try {
    await stop();
    shutdown.signal.throwIfAborted();
    if (action === 'start') await start();
    else console.log('Oggio stopped.');
  } catch (error) {
    console.error(error.message);
    await stop();
    process.exitCode = 1;
  } finally {
    release();
  }
}
