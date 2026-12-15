import { readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';

// Only dist/<target>/browser reaches the static host or the API's web root.
// Angular emits the bundled library licences in its parent directory.
const target = process.argv[2];
if (!['oggio', 'admin', 'calendars'].includes(target)) throw new Error('Choose a browser build.');
const dist = resolve('dist', target);
const root = resolve('..');
const read = (file) => readFileSync(file, 'utf8').trim();
const notices = read(join(root, 'THIRD_PARTY_NOTICES.md'))
  .split('## Dependencies and development tools')[0]
  .replace(/\[([^\]]+)\]\((?!https?:)[^)]+\)/g, '$1')
  .trim();
const sections = [
  'Oggio\n\n' + read(join(root, 'LICENSE')),
  notices,
  'Lucide and Feather\n\n' + read(join(root, 'docs/licenses/lucide.txt')),
  'DM Sans\n\n' + read(join(root, 'docs/videos/assets/dm-sans-LICENSE.txt')),
  'Fredoka\n\n' + read(join(root, 'docs/videos/assets/fredoka-LICENSE.txt')),
  read(join(dist, '3rdpartylicenses.txt')),
];
writeFileSync(join(dist, 'browser/notices.txt'), sections.join('\n\n') + '\n');
