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
  symlinkSync,
  unlinkSync,
  writeFileSync,
} from 'node:fs';
import { createRequire } from 'node:module';
import { createConnection, createServer } from 'node:net';
import { homedir } from 'node:os';
import { join, resolve } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';

const root = resolve(import.meta.dirname, '..');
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
const pipe = windows
  ? '\\\\.\\pipe\\oggio-' + createHash('sha256')
      .update(root.toLowerCase() + '\0' + homedir().toLowerCase()).digest('hex')
  : undefined;
const children = new Set();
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
    if (command.includes('/node ' + import.meta.filename + ' browser http://localhost:')) {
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
    // The running browser host owns the service handles. Only scan for
    // orphaned processes if the host is no longer available.
    if (await stopWindowsSession()) return;
    const script = readFileSync(join(root, 'tools/stop-windows.ps1'), 'utf8');
    execFileSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', script], {
      cwd: root,
      env: { ...process.env, OGGIO_CHECKOUT: root },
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
  if (windows && action === 'browser') {
    children.add(child);
    child.once('exit', () => children.delete(child));
  }
  child.unref();
  return child;
}

async function ready(child, name, check, seconds = 60) {
  for (let i = 0; i < seconds * 4; i++) {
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
  // On Windows, start the services inside the persistent browser host.
  // That keeps their handles valid after this command returns.
  const session = windows ? null : await startServices();
  const host = launch(
    'browser', process.execPath,
    [import.meta.filename, 'browser', ...(session ? [session.url] : [])], root, true,
  );
  let loaded;
  host.once('message', (message) => { loaded = message; });
  await ready(host, 'browser', () => loaded, windows ? 180 : 60);
  host.disconnect();
  const { url, target, refreshing } = session ?? loaded;
  if (refreshing) {
    console.log('Refreshing due public calendars in the background. See .oggio/calendars.log.');
  } else {
    console.warn('Calendar refresh stopped. See .oggio/calendars.log for details.');
  }
  console.log('Oggio is running at ' + url + ' (API ' + target + '). Run ' + stopCommand + ' to close it.');
}

async function startServices() {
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
  const refreshing = !calendars.failure && calendars.exitCode === null && !calendars.signalCode;
  return { url, target, refreshing };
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

async function browser(url) {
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
    page.goto(url),
  ]);
  await page.locator('og-root h1').first().waitFor();
  await page.bringToFront();
  return context;
}

async function stopWindowsSession() {
  const socket = createConnection(pipe + '-session');
  try {
    await once(socket, 'connect');
  } catch (error) {
    if (error.code === 'ENOENT') return false;
    throw error;
  }
  socket.setTimeout(15000, () => socket.destroy(Error('Oggio did not acknowledge shutdown.')));
  socket.write('stop');
  let reply = '';
  for await (const chunk of socket) reply += chunk;
  if (reply !== 'stopped') throw Error('Oggio shutdown failed. See .oggio/browser.log');
  return true;
}

async function windowsSession() {
  let context, client;
  const server = createServer((socket) => {
    socket.setTimeout(5000, () => socket.destroy());
    socket.on('error', () => socket.destroy());
    socket.once('data', (data) => {
      if (data.toString() !== 'stop' || client) return socket.destroy();
      socket.setTimeout(0);
      client = socket;
      server.close();
      shutdown.abort(Error('Local startup cancelled.'));
    });
  });
  try {
    server.listen(pipe + '-session');
    await once(server, 'listening');
    const session = await startServices();
    context = await browser(session.url);
    process.send(session);
    if (!shutdown.signal.aborted) await once(shutdown.signal, 'abort');
  } finally {
    if (server.listening) server.close();
    try {
      await context?.close();
    } finally {
      await stopChildren();
    }
    client?.end('stopped');
  }
}

async function stopChildren() {
  await Promise.all([...children].map(async (child) => {
    if (child.exitCode !== null || child.signalCode) return;
    const exited = once(child, 'exit');
    child.kill();
    await exited;
  }));
}

// Only one start or stop at a time per checkout. Windows releases a named
// pipe on exit, even after a crash, without requiring symlink privileges.
async function acquireLock() {
  if (windows) {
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
  if (windows) await windowsSession();
  else {
    await browser(process.argv[3]);
    process.send('ready');
  }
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
