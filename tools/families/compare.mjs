import { readFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

function normalized(value) {
  if (typeof value !== 'string' || !value.trim()) throw Error('Missing title or venue');
  return value.normalize('NFC').trim().replace(/\s+/gu, ' ').toUpperCase();
}

function instant(value) {
  if (typeof value !== 'string' || !/T\d\d:\d\d(?::\d\d(?:\.\d{1,7})?)?(?:Z|[+-]\d\d:\d\d)$/u.test(value)
    || !Number.isFinite(Date.parse(value))) throw Error('Use an ISO timestamp with an explicit offset');
  return Date.parse(value);
}

function session(event) {
  const start = instant(event.start);
  const end = event.end == null ? null : instant(event.end);
  if (end != null && end <= start) throw Error('Non-positive duration');
  const title = normalized(event.title);
  const venue = normalized(event.venue);
  return { title, venue, start, end };
}

function byId(rows) {
  const map = new Map();
  for (const row of rows) {
    if (!row?.id || typeof row.id !== 'string' || map.has(row.id)) throw Error('Missing or duplicate family ID');
    map.set(row.id, row);
  }
  return map;
}

// Evaluate only after discovery. No reference, URL or event name is passed to an importer.
export function compare(search, references) {
  if (!search.all) throw Error('Use the full --families --all output');
  const families = byId(search.families);
  const truth = byId(references.flatMap(file => file.families));
  if (!truth.size) throw Error('No reference families');
  const results = [];
  for (const [id, family] of truth) {
    const actual = families.get(id);
    if (!actual || actual.options?.length !== actual.eligible) throw Error('Missing or incomplete family result for ' + id);
    if (!Array.isArray(family.reference) || !family.reference.length) throw Error('Missing reference for ' + id);
    const titles = new Set();
    const options = actual.options.map((candidate, index) => {
      const facts = session(candidate);
      const featured = !titles.has(facts.title) && titles.size < 3;
      titles.add(facts.title);
      return { ...facts, rank: index + 1, featured };
    });
    const seen = new Set();
    const checks = family.reference.map(expected => {
      const { title, venue, start, end } = session(expected);
      const key = JSON.stringify([title, venue, start]);
      if (seen.has(key)) throw Error('Duplicate reference for ' + id);
      seen.add(key);
      const same = options.filter(o => o.title === title && o.venue === venue);
      const at = same.filter(o => o.start === start);
      const found = at.find(o => end == null || o.end === end);
      return {
        status: found ? 'exact' : at.length ? 'end' : same.length ? 'start' : 'absent',
        rank: found?.rank ?? null, featured: found?.featured ?? false,
      };
    });
    results.push({ id, checks });
  }
  const count = predicate => results.filter(({ checks }) => predicate(checks)).length;
  const exact = check => check.status === 'exact';
  const all = results.flatMap(row => row.checks);
  return {
    asOf: search.asOf, candidates: families.size, assessed: truth.size,
    primary: count(checks => exact(checks[0])), primaryFirst: count(checks => checks[0].rank === 1),
    primaryFeatured: count(checks => checks[0].featured), any: count(checks => checks.some(exact)),
    every: count(checks => checks.every(exact)), expected: all.length, exact: all.filter(exact).length,
    results,
  };
}

if (process.argv[1] && pathToFileURL(process.argv[1]).href === import.meta.url) {
  try {
    const [file, ...references] = process.argv.slice(2);
    if (!file || !references.length) throw Error('Usage: node tools/families/compare.mjs search.json reference.json [...]');
    const read = path => JSON.parse(readFileSync(path, 'utf8'));
    console.log(JSON.stringify(compare(read(file), references.map(read)), null, 2));
  } catch (error) {
    console.error(error.message);
    process.exitCode = 2;
  }
}
