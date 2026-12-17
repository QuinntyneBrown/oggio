import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync } from 'node:fs';
import { join, resolve } from 'node:path';

// Ingest public events into the local SQLite database with the built-in discovery job.
// Works on macOS, Linux and Windows. Leaves running servers alone: the API reads new listings.
const usage = `Usage: ./ingest [--list | --health | --estimate [--in-minutes <n>] | --watch] [--region <name>] [--source <id[,id...]>] [--for-families <file.tsv> [--origins <file.json>]] [--traffic]
       ./ingest --lineup <city-or-postal-area> [preferences]
       ./ingest --families <file.tsv> [--days 1-30] [--all [--inventory]] [--recheck-plan] [--backup 0-240] [--availability <file.json>] [--origins <file.json> [--walkways <file.geojsonseq>]]
       ./ingest --school-release <region> HH:mm

  (no options)      Fetch every approved source that is due and store its events
  --list            Show the configured sources instead of fetching
  --health          Report stored source health and coverage without fetching
  --estimate        Print due sources and request limits as JSON without contacting publishers
  --in-minutes <n>  Project --estimate up to 366 days ahead assuming no intervening refresh
  --traffic         Include per-host request counts, body bytes and requested delays on a refresh
  --region <name>   Only use sources in one region, for example Toronto
  --source <ids>    Select approved sources by ID, separated by commas
  --for-families    Skip sources whose mapped venues are beyond every family's travel limit
  --origins         Use local meeting points for matching home areas in either family command
  --walkways        Check walking detours against local Overture transportation segments
  --families <file> Search one local snapshot for every row and write JSON.
                    Defaults to three distinct activities per family over 14 days.
                    --all includes every eligible session. See tools/families/.
  --inventory       With --families and --all, compare coverage before household filtering
  --recheck-plan    Replay the saved events locally to identify sources for a targeted recheck
  --availability    Check local departure and return times with the family search
  --backup <n>      Find another reachable venue with n minutes to change plans at home
  --school-release  Get school holidays once and write optional availability JSON
  --lineup <area>   Read 14 days of local sports and music, Saturdays first
  Preferences       --ages 7,11 --interests "Books,Science" --prefer Sunday
                    --mode walk|drive --travel <1-240 minutes> --days <1-30>
                    With preferences, all interests and weekdays are included by default.
  --watch           Keep running and check again every two hours`;

const args = process.argv.slice(2);
if (args.includes('--help') || args.includes('-h')) {
  console.log(usage);
  process.exit(0);
}
const lineup = ['--lineup', '--families', '--school-release'].includes(args[0]);
const recheck = args.indexOf('--recheck-plan');
if (recheck !== -1 && (args[0] !== '--families' || args.lastIndexOf('--recheck-plan') !== recheck)) {
  console.error('Use --recheck-plan once with --families.');
  process.exit(2);
}
const inventory = args.indexOf('--inventory');
if (inventory !== -1 && (args[0] !== '--families' || !args.includes('--all') ||
    args.lastIndexOf('--inventory') !== inventory)) {
  console.error('Use --inventory once with --families and --all.');
  process.exit(2);
}
const reach = args.indexOf('--for-families');
if (reach !== -1 && (lineup || args.lastIndexOf('--for-families') !== reach ||
    !args[reach + 1]?.trim() || args[reach + 1].startsWith('--'))) {
  console.error('Use --for-families once with the TSV path on a command that reads sources.');
  process.exit(2);
}
const origins = args.indexOf('--origins');
if (origins !== -1 && ((reach === -1 && args[0] !== '--families') ||
    args.lastIndexOf('--origins') !== origins || !args[origins + 1]?.trim() || args[origins + 1].startsWith('--'))) {
  console.error('Use --origins once with a JSON file and --families or --for-families.');
  process.exit(2);
}
const walkways = args.indexOf('--walkways');
if (walkways !== -1 && (args[0] !== '--families' || origins === -1 ||
    args.lastIndexOf('--walkways') !== walkways || !args[walkways + 1]?.trim() || args[walkways + 1].startsWith('--'))) {
  console.error('Use --walkways once with a local file, --families and --origins.');
  process.exit(2);
}
const ahead = args.indexOf('--in-minutes');
if (ahead !== -1 && (lineup || !args.includes('--estimate') || args.lastIndexOf('--in-minutes') !== ahead ||
    !/^[0-9]{1,6}$/.test(args[ahead + 1] ?? '') || Number(args[ahead + 1]) > 366 * 24 * 60)) {
  console.error('Use --in-minutes once with --estimate and 0–527040 whole minutes.');
  process.exit(2);
}
if (args[0] === '--families') {
  for (let i = 1; i < args.length; i++) {
    if ((i === 1 || ['--origins', '--walkways', '--availability'].includes(args[i - 1])) &&
        args[i] && !args[i].startsWith('--'))
      args[i] = resolve(args[i]);
  }
}
for (let i = 0; !lineup && i < args.length; i++) {
  if (args[i] === '--region' && args[i + 1] && !args[i + 1].startsWith('--')) i++;
  else if (i === reach || i === origins) {
    i++;
    args[i] = resolve(args[i]);
  }
  else if (i === ahead) i++;
  else if (args[i] === '--source') {
    const ids = (args[i + 1] ?? '').toLowerCase().split(',');
    if (ids.some(id => !/^[a-f0-9]{10}$/u.test(id)) || new Set(ids).size !== ids.length || args.indexOf('--source') !== i) {
      console.error('Use --source once with distinct comma-separated source IDs.');
      process.exit(2);
    }
    i++;
  }
  else if (!['--list', '--watch', '--health', '--estimate', '--traffic'].includes(args[i])) {
    console.error(`Unknown option: ${args[i]}\n\n${usage}`);
    process.exit(2);
  }
}

const estimate = args.includes('--estimate');
if (estimate && (lineup || args.some(arg => ['--list', '--health', '--watch', '--traffic'].includes(arg)))) {
  console.error('Use --estimate with optional --region, --source, --for-families and --in-minutes.');
  process.exit(2);
}
if (!lineup && args.includes('--traffic') && (args.includes('--list') || args.includes('--health'))) {
  console.error('Use --traffic with a refresh.');
  process.exit(2);
}

const root = resolve(import.meta.dirname, '..');
mkdirSync(join(root, '.oggio'), { recursive: true, mode: 0o700 });
const sdk = join(root, '.dotnet', process.platform === 'win32' ? 'dotnet.exe' : 'dotnet');
const dotnet = existsSync(sdk) ? sdk : 'dotnet';
if (!lineup && !estimate && !args.includes('--list') && !args.includes('--health')) console.log('Ingesting public events. Sources that are not due yet are skipped.');
const result = spawnSync(
  dotnet,
  ['run', '--project', join(root, 'backend/src/Oggio.Discovery'), '--', ...args],
  {
    cwd: root,
    stdio: 'inherit',
    env: {
      ...process.env,
      OGGIO_LOCAL_NODE: process.execPath,
      DOTNET_CLI_TELEMETRY_OPTOUT: '1',
      // --watch only runs against local development SQLite, never a configured server.
      DOTNET_ENVIRONMENT: process.env.DOTNET_ENVIRONMENT ?? 'Development',
      Logging__LogLevel__Default: process.env.Logging__LogLevel__Default ?? 'Warning',
    },
  },
);
if (result.error) {
  console.error(result.error.code === 'ENOENT' ? 'The .NET SDK is missing. Install it, then try again.' : result.error.message);
  process.exit(1);
}
process.exit(result.status ?? 1);
