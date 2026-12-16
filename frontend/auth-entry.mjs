// Start downloading the lazy auth module before Angular boots on a cold sign-in or sign-up.
// Keep the ordinary shell unchanged for every other route.
import { readFileSync, writeFileSync } from 'node:fs';

const dist = 'dist/oggio';
const { outputs } = JSON.parse(readFileSync(dist + '/browser-stats.json', 'utf8'));
const auth = Object.keys(outputs).find(
  (file) => outputs[file].entryPoint === 'projects/oggio/src/app/auth/auth.ts',
);
if (!auth) throw new Error('Missing lazy sign-in module');

const shell = readFileSync(dist + '/browser/index.html', 'utf8');
const preload = `<link rel="modulepreload" href="/${auth}">`;
writeFileSync(dist + '/browser/auth.html', shell.replace('</head>', preload + '</head>'));
