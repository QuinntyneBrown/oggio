// Acceptance Test
// Traces to: L2-254
// Description: Install, update and reinstall og with the root scripts, and stop safely when they cannot.
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { chmodSync, existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { delimiter, dirname, join, resolve } from 'node:path';
import { after, test } from 'node:test';

const root = resolve(import.meta.dirname, '..');
const windows = process.platform === 'win32';
const scratch = mkdtempSync(join(tmpdir(), 'og-install-'));
after(() => rmSync(scratch, { recursive: true, force: true, maxRetries: 5 }));

const find = (name) => execFileSync(windows ? 'where.exe' : 'which', [name], { encoding: 'utf8' }).split(/\r?\n/)[0];
const installer = windows ? find('pwsh') : join(root, 'install-og.sh');
const system = windows ? [dirname(installer), join(process.env.SystemRoot, 'System32')] : ['/usr/bin', '/bin'];
const sdk = dirname(find('dotnet'));
const runtime = process.platform === 'darwin'
  ? execFileSync('/bin/bash', ['tools/og-runtime.sh'], { cwd: root, encoding: 'utf8' }).trim()
  : null;

// Each test installs for a private user, so the real one keeps its tools.
function user(name, path = []) {
  const home = join(scratch, name);
  mkdirSync(home, { recursive: true });
  const tools = join(home, '.dotnet', 'tools');
  const env = { ...process.env, DOTNET_CLI_HOME: home, DOTNET_CLI_TELEMETRY_OPTOUT: '1' };
  if (runtime && !env.DOTNET_ROOT) env.DOTNET_ROOT = runtime;
  const key = Object.keys(env).find((item) => item.toUpperCase() === 'PATH');
  // The developer may already have og on PATH. Only expose the test user's commands.
  env[key] = [...path, tools, sdk, ...system].join(delimiter);
  const og = join(tools, windows ? 'og.exe' : 'og');
  return { home, tools, og, env, key };
}

function install(env) {
  const args = windows ? ['-NoProfile', '-File', join(root, 'install-og.ps1')] : [];
  const result = spawnSync(installer, args, { cwd: root, env, encoding: 'utf8' });
  if (result.error) throw result.error;
  return { status: result.status, output: result.stdout + result.stderr };
}
const version = (who) => execFileSync(who.og, ['--version'], { encoding: 'utf8', env: who.env }).trim();
const list = (who) => execFileSync('dotnet', ['tool', 'list', '--global'], { encoding: 'utf8', env: who.env });

test('installs the checkout, then reinstalls the same version', () => {
  const who = user('fresh');
  for (const attempt of ['first', 'again']) {
    const result = install(who.env);
    assert.equal(result.status, 0, `${attempt}: ${result.output}`);
    assert.match(version(who), /^\d+\.\d+\.\d+$/);
  }
  assert.equal(list(who).match(/oggio\.cli/gi).length, 1);
});

if (runtime) {
  test('macOS verifies og in a new shell without a configured runtime or tools path', () => {
    const who = user('shell with spaces');
    const env = { ...who.env, [who.key]: [sdk, ...system].join(delimiter), SHELL: '/bin/zsh' };
    for (const name of ['DOTNET_ROOT', 'DOTNET_ROOT_ARM64', 'DOTNET_ROOT_X64']) delete env[name];
    const result = install(env);
    assert.equal(result.status, 0, result.output);
    const quote = (path) => execFileSync('/bin/bash', ['-c', 'printf %q "$1"', 'bash', path], { encoding: 'utf8' });
    assert.ok(result.output.includes(`export PATH="$PATH":${quote(who.tools)}`), result.output);
    // A machine-wide installation may already let the launcher find the runtime.
    if (spawnSync(who.og, ['--version'], { env }).status !== 0)
      assert.ok(result.output.includes(`export DOTNET_ROOT=${quote(runtime)}`), result.output);
    assert.equal(version(who), '1.0.0');
  });
}

function installOldBuild(who, packageVersion) {
  const feed = join(who.home, 'feed');
  // Give the old binary a distinct stamp even when the package version hasn't changed.
  execFileSync('dotnet', ['pack', 'backend/src/Oggio.Cli', '-c', 'Release', '-o', feed,
    '-p:Version=0.9.0', `-p:PackageVersion=${packageVersion}`, '-p:RestoreLockedMode=true'], { cwd: root, env: who.env });
  const config = join(who.home, 'nuget.config');
  writeFileSync(config, `<configuration><packageSources><clear /><add key="old" value="${feed}" /></packageSources></configuration>`);
  execFileSync('dotnet', ['tool', 'install', '--global', 'Oggio.Cli', '--version', packageVersion, '--configfile', config], { cwd: root, env: { ...who.env, NUGET_PACKAGES: join(who.home, 'packages') } });
  assert.equal(version(who), '0.9.0');
}

for (const packageVersion of ['0.9.0', '1.0.0']) {
  test(`replaces an old build packaged as ${packageVersion}`, () => {
    const who = user(`older-${packageVersion}`);
    installOldBuild(who, packageVersion);
    const result = install(who.env);
    assert.equal(result.status, 0, result.output);
    assert.equal(version(who), '1.0.0');
    assert.equal(list(who).match(/oggio\.cli/gi).length, 1);
  });
}

test('leaves another og command alone', () => {
  const other = join(scratch, 'other-bin');
  mkdirSync(other, { recursive: true });
  const fake = join(other, windows ? 'og.cmd' : 'og');
  writeFileSync(fake, windows ? '@echo other\r\n' : '#!/bin/sh\necho other\n');
  if (!windows) chmodSync(fake, 0o755);
  const who = user('collision', [other]);

  const result = install(who.env);
  assert.notEqual(result.status, 0);
  assert.match(result.output, /Another og command/);
  assert.ok(existsSync(fake));
  assert.match(readFileSync(fake, 'utf8'), /echo other/);
  assert.ok(!existsSync(who.og), 'nothing was installed');
});

test('names the missing SDK', () => {
  const who = user('no-sdk');
  // /usr/bin can contain dotnet. Expose only the shebang interpreter and dirname.
  if (!windows) {
    for (const command of ['bash', 'dirname']) symlinkSync(find(command), join(who.home, command));
  }
  const result = install({ ...who.env, [who.key]: windows ? system.join(delimiter) : who.home });
  assert.notEqual(result.status, 0);
  assert.match(result.output, /\.NET SDK/);
  assert.match(result.output, /run .*install-og/i);
  assert.ok(!existsSync(who.og));
});

test('keeps the installed command when the build fails', () => {
  const who = user('broken');
  assert.equal(install(who.env).status, 0);
  // Without Directory.Build.props the project has no target framework, so the pack fails.
  const result = install({ ...who.env, ImportDirectoryBuildProps: 'false' });
  assert.notEqual(result.status, 0);
  assert.match(result.output, /Packing failed/);
  assert.equal(version(who), '1.0.0');
});
