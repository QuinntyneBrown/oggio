// Acceptance Test
// Traces to: L2-253
// Description: Pack og, install it as a .NET tool outside the checkout and run the installed command.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { after, before, test } from 'node:test';

const root = resolve(import.meta.dirname, '..');
const scratch = mkdtempSync(join(tmpdir(), 'og-tool-'));
const feed = join(scratch, 'feed');
const tools = join(scratch, 'tools');
const og = join(tools, process.platform === 'win32' ? 'og.exe' : 'og');
// A private package cache keeps an earlier build with the same version out of this one.
const env = { ...process.env, DOTNET_CLI_TELEMETRY_OPTOUT: '1' };
const dotnet = (args, extra = {}) => execFileSync('dotnet', args, { cwd: root, encoding: 'utf8', env: { ...env, ...extra } });
const installed = (...args) => execFileSync(og, args, { cwd: scratch, encoding: 'utf8', env });

before(() => {
  dotnet(['pack', 'backend/src/Oggio.Cli', '-c', 'Release', '-o', feed, '-p:RestoreLockedMode=true']);
  const config = join(scratch, 'nuget.config');
  writeFileSync(config, `<configuration><packageSources><clear /><add key="og" value="${feed}" /></packageSources></configuration>`);
  dotnet(['tool', 'install', 'Oggio.Cli', '--tool-path', tools, '--configfile', config], { NUGET_PACKAGES: join(scratch, 'packages') });
});
after(() => rmSync(scratch, { recursive: true, force: true }));

test('the installed command prints the package version', () => {
  const [, version] = readdirSync(feed)[0].match(/^Oggio\.Cli\.(.+)\.nupkg$/i);
  assert.equal(installed('--version').trim(), version);
});

test('the installed command explains itself without a database', () => {
  assert.match(installed('--help'), /og events import --production --input events\.json --dry-run/);
});
