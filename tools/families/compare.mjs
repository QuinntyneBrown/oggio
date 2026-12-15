import { readFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

function normalized(value) {
  if (typeof value !== 'string' || !value.trim()) throw Error('Missing title or venue');
  return value.normalize('NFC').trim().replace(/\s+/gu, ' ').toUpperCase();
}

export function instant(value) {
  const iso = /^(\d{4}-\d\d-\d\d)T(?:[01]\d|2[0-3]):[0-5]\d(?::[0-5]\d(?:\.(\d{1,7}))?)?(?:Z|[+-](?:(?:0\d|1[0-3]):[0-5]\d|14:00))$/u;
  const match = typeof value === 'string' && iso.exec(value);
  if (!match || !Number.isFinite(Date.parse(value)) || new Date(match[1]).toISOString().slice(0, 10) !== match[1])
    throw Error('Use an ISO timestamp with a real date and explicit offset');
  // Date.parse loses sub-millisecond precision. Keep all seven .NET digits.
  return new Date(value).toISOString().slice(0, 19) + '.' + (match[2] ?? '').padEnd(7, '0') + 'Z';
}

export function session(event) {
  const start = instant(event.start);
  const end = event.end == null ? null : instant(event.end);
  if (end != null && end <= start) throw Error('Non-positive duration');
  const title = normalized(event.title);
  const venue = normalized(event.venue);
  return { title, venue, start, end };
}

// Mirror FamilyResult.Shortlist for display only. The comparison below
// still requires the credited publisher's full title, including accents.
export function shortlistIndices(options) {
  const titles = new Set();
  const slots = new Set();
  const indices = [];
  for (const [index, option] of options.entries()) {
    const { title, venue, start, end } = session(option);
    if (titles.has(title)) continue;
    titles.add(title);
    if (end != null) {
      const plain = title.normalize('NFD').replace(/[\u0300-\u036f]/gu, '');
      const key = JSON.stringify([plain, venue, start, end, option.price, option.minAge, option.maxAge]);
      if (slots.has(key)) continue;
      slots.add(key);
    }
    indices.push(index);
    if (indices.length === 3) break;
  }
  return indices;
}

function publicPage(value) {
  if (typeof value !== 'string' || !URL.canParse(value)) return false;
  const link = new URL(value);
  return link.protocol === 'https:' && !link.username && !link.password && !link.port && !link.hash
    && (link.pathname !== '/' || link.search.length > 1);
}

// A second publisher may append a venue to the organizer's title. Keep this
// evidence separate. The entire title must also identify the organizer's URL,
// so a single admission page or a reused season pass cannot count.
function organizerRank(options, expected, { title, venue, start, end }) {
  if (end == null || !publicPage(expected.url)) return null;
  const page = new URL(expected.url);
  const path = page.pathname.split('/').filter(Boolean);
  if (page.search || path.length < 2) return null;
  const words = text => text.toUpperCase().match(/[\p{L}\p{N}]+/gu)?.join(' ') ?? '';
  const label = words(title);
  if (!label.includes(' ') || words(path.at(-1)) !== label) return null;
  const at = options.filter(o => o.organizer === expected.url && o.venue === venue &&
    o.start === start && o.end === end);
  if (at.length !== 1) return null;
  const name = words(at[0].title);
  return name === label || name.startsWith(label + ' AT ') ? at[0].rank : null;
}

export function byId(rows) {
  const map = new Map();
  for (const row of rows) {
    if (!row?.id || typeof row.id !== 'string' || map.has(row.id)) throw Error('Missing or duplicate family ID');
    map.set(row.id, row);
  }
  return map;
}

function occurrence(item) {
  const branch = item.publisherVenue == null ? null : normalized(item.publisherVenue);
  return { ...session(item), branch, url: item.url };
}

// An optional inventory comes from the same merged calendar, before the
// household filters. It never gives a family credit for an ineligible option.
function calendarIndex(search) {
  if (search.inventory == null) return null;
  if (!Array.isArray(search.inventory) || search.inventory.length !== search.listings)
    throw Error('Incomplete calendar inventory');
  const titles = new Map();
  for (const item of search.inventory) {
    const data = occurrence(item);
    if (!titles.has(data.title)) titles.set(data.title, []);
    titles.get(data.title).push(data);
  }
  return titles;
}

// These are not calendar entries. Count a held schedule only when all
// four facts agree, including the published finish, with no venue aliases.
function pendingIndex(search) {
  if (search.pendingAudience == null) return null;
  if (search.inventory == null || !Array.isArray(search.pendingAudience))
    throw Error('Missing inventory or invalid audience review');
  const held = new Set();
  for (const item of search.pendingAudience) {
    const facts = session(item);
    if (facts.end == null || !publicPage(item.url)) throw Error('Incomplete schedule for audience review');
    held.add(JSON.stringify(facts));
  }
  return held;
}

function coverage(titles, { title, venue, start, end }, url) {
  const sameTitle = titles.get(title);
  if (!sameTitle) return 'absent';
  const allowBranch = publicPage(url);
  const place = sameTitle.filter(o => o.venue === venue || (allowBranch && o.branch === venue && o.url === url));
  if (!place.length) return 'venue';
  const at = place.filter(o => o.start === start);
  if (!at.length) return 'start';
  const matches = at.filter(o => end == null || o.end === end);
  if (!matches.length) return 'end';
  return matches.some(o => o.venue === venue) ? 'exact' : 'publisher';
}

// Evaluate only after discovery. No reference, URL or event name is passed to an importer.
export function compare(search, references) {
  if (search.all !== true) throw Error('Use the full --families --all output');
  const inventory = calendarIndex(search);
  const pending = pendingIndex(search);
  const families = byId(search.families);
  const truth = byId(references.flatMap(file => file.families));
  if (!truth.size) throw Error('No reference families');
  const results = [];
  const sessions = new Map();
  for (const [id, family] of truth) {
    const actual = families.get(id);
    if (!Array.isArray(actual?.options) || actual.options.length !== actual.eligible)
      throw Error('Missing or incomplete family result for ' + id);
    if (!Array.isArray(family.reference) || !family.reference.length) throw Error('Missing reference for ' + id);
    const selected = new Set(shortlistIndices(actual.options));
    const options = actual.options.map((candidate, index) => {
      const facts = occurrence(candidate);
      if (inventory && !inventory.get(facts.title)?.some(o => o.venue === facts.venue &&
          o.start === facts.start && o.end === facts.end && o.branch === facts.branch &&
          (o.branch == null || o.url === facts.url)))
        throw Error('Calendar inventory differs from family result for ' + id);
      return { ...facts, rank: index + 1, featured: selected.has(index), organizer: candidate.organizerUrl };
    });
    const seen = new Set();
    const checks = family.reference.map(expected => {
      const requested = session(expected);
      const { title, venue, start, end } = requested;
      const key = JSON.stringify([title, venue, start]);
      if (seen.has(key)) throw Error('Duplicate reference for ' + id);
      seen.add(key);
      const same = options.filter(o => o.title === title && o.venue === venue);
      const at = same.filter(o => o.start === start);
      const found = at.find(o => end == null || o.end === end);
      // Distinguish the publisher's own location field from our display venue.
      // This separate measurement needs the exact publisher URL as well.
      const original = !found && publicPage(expected.url) && options.find(o =>
        o.title === title && o.branch === venue && o.url === expected.url && o.start === start &&
        (end == null || o.end === end));
      const shared = sessions.get(key) ?? { end, requested: 0, matched: 0, confirmed: 0 };
      if (shared.end !== end) throw Error('Conflicting end times for ' + id);
      shared.requested++;
      if (found) shared.matched++;
      if (found || original) shared.confirmed++;
      sessions.set(key, shared);
      const calendar = inventory && coverage(inventory, requested, expected.url);
      return {
        ...(inventory && { calendar }),
        ...(calendar !== 'exact' && calendar !== 'publisher' &&
          pending?.has(JSON.stringify(requested)) && { pendingAudience: true }),
        status: found ? 'exact' : at.length ? 'end' : same.length ? 'start' : 'absent',
        ...(!found && !original && at.length === 1 && at[0].end == null ? { unconfirmedEndRank: at[0].rank } : {}),
        rank: found?.rank ?? null, featured: found?.featured ?? false,
        originalRank: original?.rank ?? null, originalFeatured: original?.featured ?? false,
        organizerRank: found || original ? null : organizerRank(options, expected, { title, venue, start, end }),
      };
    });
    results.push({ id, checks });
  }
  const count = predicate => results.filter(({ checks }) => predicate(checks)).length;
  const exact = check => check.status === 'exact';
  const confirmed = check => exact(check) || check.originalRank != null;
  const all = results.flatMap(row => row.checks);
  const unique = [...sessions.values()];
  const inCalendar = check => check.calendar === 'exact' || check.calendar === 'publisher';
  return {
    asOf: search.asOf, candidates: families.size, assessed: truth.size,
    primary: count(checks => exact(checks[0])), primaryFirst: count(checks => checks[0].rank === 1),
    primaryFeatured: count(checks => checks[0].featured), any: count(checks => checks.some(exact)),
    every: count(checks => checks.every(exact)), expected: all.length, exact: all.filter(exact).length,
    unique: unique.length, uniqueExact: unique.filter(s => s.matched > 0).length,
    uniqueForEveryFamily: unique.filter(s => s.matched === s.requested).length,
    uniqueWithoutEnd: unique.filter(s => s.end == null).length,
    publisher: {
      originalOnly: all.filter(c => c.originalRank != null).length,
      primary: count(checks => confirmed(checks[0])),
      primaryFirst: count(checks => (checks[0].rank ?? checks[0].originalRank) === 1),
      primaryFeatured: count(checks => checks[0].featured || checks[0].originalFeatured),
      any: count(checks => checks.some(confirmed)), every: count(checks => checks.every(confirmed)),
      confirmed: all.filter(confirmed).length, unique: unique.filter(s => s.confirmed > 0).length,
      uniqueForEveryFamily: unique.filter(s => s.confirmed === s.requested).length,
    },
    organizerOnly: all.filter(c => c.organizerRank != null).length,
    ...(inventory && { calendar: {
      exact: all.filter(c => c.calendar === 'exact').length,
      originalOnly: all.filter(c => c.calendar === 'publisher').length,
      confirmed: all.filter(inCalendar).length,
      filtered: all.filter(c => inCalendar(c) && !confirmed(c)).length,
      ...(pending && { pendingAudience: all.filter(c => c.pendingAudience).length }),
    } }),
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
