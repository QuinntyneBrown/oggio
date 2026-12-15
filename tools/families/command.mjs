import { existsSync, realpathSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

// Older Node releases can resolve the module through a symlink while argv
// keeps the path used to launch it. Compare real paths on those releases.
export function command(meta, run) {
  const script = process.argv[1];
  const main = meta.main ?? (script && existsSync(script) && pathToFileURL(realpathSync(script)).href === meta.url);
  if (!main) return;
  try {
    run(process.argv.slice(2));
  } catch (error) {
    console.error(error.message);
    process.exitCode = 2;
  }
}
