// Journey tracker check (L2-106): docs/journeys.md repeats counts that docs/specs/L2.md decides.
// Usage: node tools/tracker.mjs [--check | --write]. --check fails for a stale count, a requirement counted
// twice or not at all, and a journey that claims more than its requirements. It runs with ./ci trace.
// --write corrects the counts. The other problems need a person.
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');

/** Whole percent. Unfinished work never rounds up to 100. */
export const percent = (done, total) => {
  if (!total) return 0;
  return done === total ? 100 : Math.min(99, Math.round((done / total) * 100));
};

/** The status words in use. Work that the design replaced or removed is retired, not missing. */
const known = ['Implemented', 'Partial', 'Gap', 'Planned', 'Superseded', 'Removed'];
const retiredStatus = (status) => status === 'Superseded' || status === 'Removed';

/** Every L2 ID with the first word of its status. */
export function statuses(spec, problems = [], criteria = new Map()) {
  const found = new Map();
  for (const section of spec.split(/^(?=## L2-\d+:)/m)) {
    const id = section.match(/^## (L2-\d+):/)?.[1];
    if (!id) continue;
    if (found.has(id)) problems.push(`Duplicate register entry for ${id}.`);
    found.set(id, section.match(/\*\*Status:\*\* (\w+)/)?.[1] ?? 'missing');
    const acceptance = section.split('**Acceptance Criteria:**')[1];
    if (acceptance) criteria.set(id, acceptance.match(/^\d+\. /gm)?.length ?? 0);
  }
  return found;
}

/** The IDs that a table cell names, with ranges such as L2-001–L2-077 filled in. */
export function ids(cell) {
  return [...cell.matchAll(/(?<![#\w/-])L2-(\d+)(?:–L2-(\d+))?/g)].flatMap(([, first, last = first]) =>
    Array.from({ length: last - first + 1 }, (_, i) => 'L2-' + String(Number(first) + i).padStart(3, '0')));
}

const slug = (heading) => heading.toLowerCase().replace(/[^\w\s-]/g, '').trim().replace(/\s/g, '-');

/** The tracker with correct counts, and everything that a count cannot fix. */
export function review(journeys, spec) {
  const unfixable = [];
  const criteriaCounts = new Map();
  const register = statuses(spec, unfixable, criteriaCounts);
  const scores = new Map();
  function validate(name, list) {
    for (const [i, id] of list.entries()) {
      if (!register.has(id)) unfixable.push(`"${name}" names ${id}, which is not in the register.`);
      if (list.indexOf(id) !== i) unfixable.push(`"${name}" repeats ${id}.`);
    }
  }
  const count = (list) => {
    const of = (status) => list.filter((id) => register.get(id) === status).length;
    const retired = list.filter((id) => retiredStatus(register.get(id))).length;
    return {
      done: of('Implemented'), partial: of('Partial'),
      gaps: of('Gap'), retired, total: list.length - retired,
    };
  };
  const everyone = [...register.keys()];
  const areas = [];
  const sections = new Map();
  const breakdowns = new Map();
  let section = '';
  let headline = false;

  const lines = journeys.split('\n').map((line) => {
    if (line.startsWith('## ')) section = slug(line.slice(3));
    const name = line.match(/^\| \[?([^\]|]+)/)?.[1].trim();
    if (line.startsWith('| Area | Requirements |') && line.endsWith('| Completion |') && sections.has(section))
      breakdowns.set(section, []);

    // Area rows: requirements in backticks, then implemented, partial and gaps.
    // The register's table ends with retired requirements, the shared table with a percentage.
    const area = line.match(/^(\| .*?)(\| )((?:`L2-\d+(?:–L2-\d+)?`(?:, )?)+)( \| )\d+\/\d+ \| \d+ \| \d+ \| \d+(%?) \|$/);
    if (area) {
      const list = ids(area[3]);
      validate(name, list);
      const { done, partial, gaps, retired, total } = count(list);
      // The shared table breaks down one row of the register's table.
      if (!area[5]) {
        areas.push(list);
        for (const [, anchor] of area[1].matchAll(/\(#([\w-]+)\)/g)) sections.set(anchor, list);
      } else breakdowns.get(section)?.push(list);
      return `${area[1]}${area[2]}${area[3]}${area[4]}${done}/${total} | ${partial} | ${gaps} | ${area[5] ? percent(done, total) + '%' : retired} |`;
    }

    // Journey rows: the share of the named requirements that are implemented. Admin rows score their
    // criteria as 2/3 instead, and 100% there still needs every requirement implemented.
    const row = line.startsWith('| [') && line.match(/^(.*\| )(\d+)(% \|(?: [\d.]+ \|)?)$/);
    if (row) {
      const cells = line.split(' | ').slice(1);
      const named = ids(cells.filter((cell) => /^[\s`[]*L2-\d/.test(cell)).join(' '));
      if (!named.length) unfixable.push(`"${name}" has no requirement IDs.`);
      validate(name, named);
      const criteria = line.match(/\| (\d+)\/(\d+) \| \d+% \|/);
      if (named.length && named.every((id) => register.has(id))) {
        const own = count(named);
        if (!own.total) unfixable.push(`"${name}" has no active requirements. Move it to the history.`);
        if (!criteria) return row[1] + percent(own.done, own.total) + row[3];
        const met = Number(criteria[1]);
        const possible = Number(criteria[2]);
        const expected = criteriaCounts.get(named[0]);
        if (!possible || met > possible || named.length !== 1 || (expected !== undefined && possible !== expected))
          unfixable.push(`"${name}" has invalid criteria ${met}/${possible} for ${named[0]}.`);
        const totals = scores.get(section) ?? { met: 0, possible: 0, scored: new Set() };
        if (totals.scored.has(named[0])) unfixable.push(`Criteria review repeats ${named[0]}.`);
        totals.scored.add(named[0]);
        totals.met += met;
        totals.possible += possible;
        scores.set(section, totals);
        const score = percent(met, possible);
        if (score === 100)
          for (const id of named.filter((id) => !retiredStatus(register.get(id)) && register.get(id) !== 'Implemented'))
            unfixable.push(`"${name}" claims 100%, but ${id} is ${register.get(id)}.`);
        return row[1] + score + row[3];
      }
    }
    return line;
  });

  const { done, partial, gaps, retired, total } = count(everyone);
  for (const [anchor, rows] of breakdowns) {
    const expected = sections.get(anchor);
    for (const id of expected) {
      const times = rows.filter((list) => list.includes(id)).length;
      if (times !== 1) unfixable.push(`${id} is counted in ${times} rows of #${anchor}.`);
    }
    for (const id of rows.flat())
      if (!expected.includes(id)) unfixable.push(`${id} falls outside #${anchor}.`);
  }
  section = '';
  const corrected = lines.map((line) => {
    if (line.startsWith('## ')) section = slug(line.slice(3));
    if (/^\*\*\d+ of \d+ journey criteria met/.test(line)) {
      const { met, possible, scored } = scores.get(section) ?? { met: 0, possible: 0, scored: new Set() };
      if (!possible) unfixable.push(`Missing criteria for ${section}.`);
      const range = line.match(/L2-\d+ through L2-\d+/);
      if (range) {
        const expected = ids(range[0].replace(' through ', '–'));
        for (const id of expected)
          if (!scored.has(id)) unfixable.push(`Missing criteria for ${id}.`);
        for (const id of scored)
          if (!expected.includes(id)) unfixable.push(`Criteria for ${id} fall outside ${range[0]}.`);
      }
      return line.replace(/\d+ of \d+ journey criteria met \(\d+%\)/,
        `${met} of ${possible} journey criteria met (${percent(met, possible)}%)`);
    }
    if (!section && /\d+ of \d+ requirements implemented \(\d+%\)/.test(line)) {
      headline = /\*\*\d+ gaps\*\* and \*\*\d+ partial requirements\*\*/.test(line);
      return line
        .replace(/\d+ of \d+ requirements implemented \(\d+%\)/, `${done} of ${total} requirements implemented (${percent(done, total)}%)`)
        .replace(/\*\*\d+ gaps\*\* and \*\*\d+ partial requirements\*\*/, `**${gaps} gaps** and **${partial} partial requirements**`);
    }
    const summary = /^\*\*(?:Planned · )?\d+ of \d+ (?:new )?(?:requirements )?(?:fully )?implemented(?: \(\d+%\))?\.\*\*/;
    if (!sections.has(section) || !summary.test(line)) return line;
    const own = count(sections.get(section));
    sections.delete(section);
    return line.replace(summary, `**${own.done} of ${own.total} implemented (${percent(own.done, own.total)}%).**`);
  });

  const before = journeys.split('\n');
  const problems = corrected.flatMap((line, i) =>
    line === before[i] ? [] : [`Line ${i + 1} is out of date. It should read: ${line.slice(0, 220)}`]);
  if (!headline) problems.push('The headline counts were not found.');
  for (const anchor of sections.keys()) problems.push(`Missing completion summary for #${anchor}.`);
  const listed = areas.flat();
  if (retired !== count(listed).retired) problems.push('Retired requirements are missing from the areas.');
  for (const id of everyone) {
    const times = areas.filter((list) => list.includes(id)).length;
    if (times !== 1) problems.push(`${id} is counted in ${times} areas.`);
  }
  for (const [id, status] of register)
    if (!known.includes(status)) problems.push(`${id} has no usable status.`);
  return { text: corrected.join('\n'), problems: [...problems, ...unfixable] };
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const path = join(root, 'docs/journeys.md');
  const read = (file) => readFileSync(file, 'utf8');
  const source = read(path);
  const newline = source.includes('\r\n') ? '\r\n' : '\n';
  const spec = read(join(root, 'docs/specs/L2.md')).replaceAll('\r\n', '\n');
  let result = review(source.replaceAll('\r\n', '\n'), spec);
  if (process.argv.includes('--write')) {
    writeFileSync(path, result.text.replaceAll('\n', newline));
    result = review(result.text, spec);
  }
  for (const problem of result.problems) console.error('✗ ' + problem);
  if (!result.problems.length) console.log('docs/journeys.md agrees with docs/specs/L2.md.');
  else if (process.argv.includes('--check')) {
    console.error('Run `node tools/tracker.mjs --write` to correct the counts.');
    process.exitCode = 1;
  }
}
