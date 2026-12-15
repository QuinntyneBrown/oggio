// Consistency check: docs/detailed-designs/README.md against L2, feature READMEs and the mock manifest.
import { readFileSync, existsSync, readdirSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const read = (p) => readFileSync(join(root, p), 'utf8');

export function check() {
  const problems = [];
  const readme = read('docs/detailed-designs/README.md');
  const l2 = read('docs/specs/L2.md');
  const manifest = JSON.parse(read('docs/mocks/manifest.json'));

  const l2Ids = [...l2.matchAll(/^## (L2-\d+):/gm)].map((m) => m[1]);
  const matrix = new Set([...readme.matchAll(/\| \[`(L2-\d+)`\]/g)].map((m) => m[1]));
  const noDesign = new Set(); // L2 IDs the README states have no detailed design yet
  const scoreNote = readme.match(/`L2-(\d+)` to `L2-(\d+)`/);
  if (scoreNote) for (let n = +scoreNote[1]; n <= +scoreNote[2]; n++) noDesign.add(`L2-${n}`);
  for (const id of l2Ids) if (!matrix.has(id) && !noDesign.has(id)) problems.push(`${id} is in L2 but missing from the requirements matrix`);
  for (const id of matrix) if (!l2Ids.includes(id)) problems.push(`${id} is in the matrix but not in L2`);

  for (const m of readme.matchAll(/\]\(((?!https?:)[^)#]+)(#[^)]*)?\)/g)) {
    const target = join(root, 'docs/detailed-designs', m[1]);
    if (!existsSync(target)) problems.push(`broken link ${m[1]}`);
  }

  const featureDirs = [];
  for (const sub of readdirSync(join(root, 'docs/detailed-designs'), { withFileTypes: true }).filter((d) => d.isDirectory()))
    for (const f of readdirSync(join(root, 'docs/detailed-designs', sub.name), { withFileTypes: true }).filter((d) => d.isDirectory()))
      featureDirs.push(`${sub.name}/${f.name}/README.md`);
  for (const f of featureDirs) if (!readme.includes(`](${f}`)) problems.push(`feature design ${f} is not linked from the README`);

  // The Oggio score mocks have requirements and no detailed design yet (see the README intro).
  const scoreOnly = (s, st) => /score/.test(s.id) || (s.id === 'admin-events' && st === 'review');
  const coverage = readme.slice(readme.indexOf('## Mock coverage'));
  for (const s of manifest.screens) {
    const dir = { page: 'pages', dialog: 'dialogs', notification: 'notifications' }[s.kind];
    for (const st of s.states)
      if (!scoreOnly(s, st) && !coverage.includes(`](../mocks/${dir}/${s.id}/${st}.html)`)) problems.push(`mock state ${s.id}/${st} is not in the mock coverage table`);
  }
  const designed = manifest.screens.filter((s) => !/score/.test(s.id));
  const stateCount = designed.reduce((n, s) => n + s.states.filter((st) => !scoreOnly(s, st)).length, 0);
  const claim = readme.match(/(\d+) mock states across (\d+) screens/);
  if (!claim || +claim[1] !== stateCount || +claim[2] !== designed.length)
    problems.push(`README claims ${claim?.[1]} states across ${claim?.[2]} screens; manifest has ${stateCount} across ${designed.length}`);
  const featureCount = readme.match(/The (\d+) feature designs/);
  if (!featureCount || +featureCount[1] !== featureDirs.length) problems.push(`README claims ${featureCount?.[1]} feature designs; found ${featureDirs.length}`);
  const l2Claim = readme.match(/(\d+) detailed requirements/);
  if (!l2Claim || +l2Claim[1] !== matrix.size) problems.push(`README claims ${l2Claim?.[1]} detailed requirements; matrix has ${matrix.size}`);
  return problems;
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const p = check();
  if (p.length) { console.error(p.map((x) => `- ${x}`).join('\n')); process.exit(1); }
  console.log('detailed designs README is consistent');
}
