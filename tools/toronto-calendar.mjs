import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync } from 'node:fs';
import { join, resolve } from 'node:path';

// Prepare a local build directory only. No upload, cloud credentials or household data.
const root = resolve(import.meta.dirname, '..');
const web = join(root, 'frontend/dist/calendars/browser');
if (!existsSync(join(web, 'index.html'))) throw Error('Build the public calendar site first.');
const runtime = join(root, '.oggio');
mkdirSync(runtime, { recursive: true, mode: 0o700 });
const database = process.env.LocalDatabase
  ? resolve(process.env.LocalDatabase)
  : join(runtime, 'public-calendars.db');
if (database === web || database.startsWith(web + '/')) throw Error('Keep the database outside the web root.');
const mode = process.argv.includes('--libraries') ? '--export-ontario' : '--export-toronto';
const sdk = join(root, '.dotnet/dotnet');
execFileSync(
  existsSync(sdk) ? sdk : 'dotnet',
  ['run', '--project', 'backend/src/Oggio.Discovery', '-c', 'Release', '--', mode, web],
  {
    cwd: root,
    stdio: 'inherit',
    env: {
      ...process.env,
      LocalDatabase: database,
      ConnectionStrings__Sql: '',
      Logging__LogLevel__Default: 'Warning',
    },
  },
);
