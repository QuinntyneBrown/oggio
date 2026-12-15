// Acceptance traceability report (L2-106): validates the opening header of every acceptance file
// and lists implemented L2 requirements that no acceptance file traces to.
// Usage: node tools/trace.mjs [--json | --check]. --check fails with each offending path or requirement ID,
// and is the pull request and main gate (./ci trace).
import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const skip = new Set(['node_modules', 'bin', 'obj', 'dist', 'coverage', 'test-results', '.git']);

export const suites = [
  { name: 'xUnit', dir: 'backend/tests', match: (f) => f.endsWith('.cs') },
  { name: 'Vitest', dir: 'frontend/projects', match: (f) => f.endsWith('.spec.ts') },
  { name: 'Playwright', dir: 'frontend/e2e', match: (f) => f.endsWith('.spec.ts') },
  { name: 'Node', dir: 'tools', match: (f) => f.endsWith('.test.mjs') },
];

/** L2 IDs from `## L2-nnn:` headings, and the subset whose Status is Implemented. */
export function parseSpec(markdown) {
  const all = new Set();
  const implemented = new Set();
  for (const section of markdown.split(/^(?=## L2-\d+:)/m)) {
    const id = section.match(/^## (L2-\d+):/)?.[1];
    if (!id) continue;
    all.add(id);
    if (/\*\*Status:\*\* Implemented/.test(section)) implemented.add(id);
  }
  return { all, implemented };
}

/**
 * Parses the three opening comment lines. Body-only references do not count.
 * A file that opens with `// Unit Test: <reason>` is a helper check with no L2 behaviour of its own.
 * It is counted apart and never claims coverage.
 */
export function parseHeader(source, known) {
  const lines = source.replace(/^﻿/, '').split(/\r?\n/);
  const comment = (line) => line?.match(/^\/\/\s?(.*)$/)?.[1];
  const problems = [];
  if (/^Unit Test:\s*\S/.test(comment(lines[0]) ?? '')) return { ids: [], problems: [], unit: true };
  if (comment(lines[0])?.trim() !== 'Acceptance Test') return { ids: [], problems: ['missing "// Acceptance Test" on the first line'] };
  const traces = comment(lines[1])?.match(/^Traces to:\s*(.*)$/);
  if (!traces) problems.push('missing "// Traces to:" on the second line');
  if (!/^Description:\s*\S/.test(comment(lines[2]) ?? '')) problems.push('missing "// Description:" on the third line');
  const ids = traces ? traces[1].split(',').map((s) => s.trim()).filter(Boolean) : [];
  if (traces && !ids.length) problems.push('"Traces to:" lists no IDs');
  for (const id of ids) {
    if (!/^L2-\d{3}$/.test(id)) problems.push(`malformed ID "${id}"`);
    else if (!known.has(id)) problems.push(`unknown ID ${id}`);
  }
  return { ids: ids.filter((id) => known.has(id)), problems };
}

export function analyse(files, spec) {
  const offenders = [];
  const covered = new Set();
  const perSuite = {};
  for (const { suite, path, source } of files) {
    // An xUnit file with no [Fact] or [Theory] is a fixture or helper. It claims nothing and is not reported.
    if (suite === 'xUnit' && !/\[(Fact|Theory)\b/.test(source)) { (perSuite[suite] ??= { files: 0, units: 0, ids: new Set() }).helpers = (perSuite[suite].helpers ?? 0) + 1; continue; }
    const { ids, problems, unit } = parseHeader(source, spec.all);
    const s = (perSuite[suite] ??= { files: 0, units: 0, ids: new Set() });
    if (unit) { s.units++; continue; }
    s.files++;
    for (const id of ids) { covered.add(id); s.ids.add(id); }
    if (problems.length) offenders.push({ suite, path, problems });
  }
  const uncovered = [...spec.implemented].filter((id) => !covered.has(id)).sort();
  return { offenders, uncovered, perSuite, distinct: covered.size, implemented: spec.implemented.size };
}

/** One line per problem, each naming the file or the requirement ID to fix. */
export function failures(result) {
  return [
    ...result.offenders.map((o) => `${o.path}: ${o.problems.join('; ')}`),
    ...result.uncovered.map((id) => `${id} is Implemented in docs/specs/L2.md but no acceptance test traces to it`),
  ];
}

function walk(dir, match, out = []) {
  for (const e of readdirSync(dir, { withFileTypes: true })) {
    if (skip.has(e.name)) continue;
    const p = join(dir, e.name);
    if (e.isDirectory()) walk(p, match, out);
    else if (match(e.name)) out.push(p);
  }
  return out;
}

export function collect() {
  return suites.flatMap((s) =>
    walk(join(root, s.dir), s.match).map((p) => ({ suite: s.name, path: relative(root, p).replaceAll('\\', '/'), source: readFileSync(p, 'utf8') })));
}

export function report(result) {
  const out = [];
  for (const [name, s] of Object.entries(result.perSuite)) out.push(`${name}: ${s.files} acceptance files, ${s.units} unit-only files${s.helpers ? `, ${s.helpers} helper files` : ''}, ${s.ids.size} distinct requirements`);
  out.push(`All suites: ${result.distinct} distinct requirements traced; ${result.implemented} implemented`);
  out.push('', `Files with a missing or invalid header (${result.offenders.length}):`);
  for (const o of result.offenders) out.push(`  ${o.path}: ${o.problems.join('; ')}`);
  out.push('', `Implemented requirements with no acceptance test (${result.uncovered.length}):`);
  out.push(result.uncovered.length ? '  ' + result.uncovered.join(', ') : '  none');
  return out.join('\n');
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const spec = parseSpec(readFileSync(join(root, 'docs/specs/L2.md'), 'utf8'));
  const result = analyse(collect(), spec);
  const problems = failures(result);
  if (process.argv.includes('--check')) {
    console.log(report(result));
    if (problems.length) {
      console.error(`\nAcceptance traceability failed (${problems.length}):\n` + problems.map((p) => '  ✗ ' + p).join('\n'));
      process.exitCode = 1;
    }
  } else console.log(process.argv.includes('--json')
    ? JSON.stringify({ ...result, perSuite: Object.fromEntries(Object.entries(result.perSuite).map(([k, v]) => [k, { files: v.files, units: v.units, helpers: v.helpers ?? 0, ids: [...v.ids] }])) }, null, 2)
    : report(result));
}
