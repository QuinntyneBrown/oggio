import { readFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';
import { parseArgs } from 'node:util';
import { byId, instant, session } from './compare.mjs';
import { browsePage, citations, event, page } from './report.mjs';

export { browsePage };

function labels(text) {
  const [header, ...rows] = text.replace(/^\uFEFF/u, '').trimEnd().split(/\r?\n/u);
  const keys = header.split('\t');
  const columns = ['id', 'family', 'mode'].map(k => keys.indexOf(k));
  if (columns.includes(-1) || new Set(keys).size !== keys.length) throw Error('Expected id, family and mode in the TSV');
  return byId(rows.filter(Boolean).map(line => {
    const cells = line.split('\t');
    const [id, family, mode] = columns.map(i => cells[i]?.trim());
    if (!['walk', 'drive'].includes(mode)) throw Error('Invalid travel mode');
    return { id, family, mode };
  }));
}

function option(raw, rank, family, dateFor) {
  session(raw);
  const item = event(raw);
  const date = dateFor(Date.parse(item.start));
  const { minutes, interests, trip } = item;
  if (date < family.from || date > family.through || !item.url ||
      !Number.isSafeInteger(minutes) || minutes < 0 ||
      (raw.price != null && !(Number.isFinite(raw.price) && raw.price >= 0)) ||
      !interests?.length || interests.some(t => !t.trim())) throw Error('Incomplete outing for ' + family.id);
  for (const time of [item.registerBy, item.verifiedAt, item.publisherUpdatedAt, item.earlier?.start,
    item.conflict?.otherStart]) if (time != null) instant(time);
  if (trip) {
    const leg = trip.travelMinutes * 60000;
    if (!Number.isSafeInteger(trip.travelMinutes) || trip.travelMinutes < minutes ||
        Date.parse(instant(trip.leaveBy)) + leg > Date.parse(item.start) ||
        (item.end == null) !== (trip.homeAt == null) ||
        (trip.homeAt != null && Date.parse(instant(trip.homeAt)) < Date.parse(item.end) + leg))
      throw Error('Invalid trip for ' + family.id);
  }
  return { ...item, date, rank, interests: [...new Set(interests)] };
}

// Keep only eligible options. No review file, raw inventory, location or
// household constraints are needed to narrow a saved search.
export function browse(search, tsv, credits) {
  if (search.all !== true || !search.families?.length || !Number.isSafeInteger(search.days) || search.days < 1)
    throw Error('Use the full --families --all output');
  instant(search.asOf);
  const profiles = tsv == null ? null : labels(tsv);
  const rows = byId(search.families);
  if (profiles && profiles.size !== rows.size) throw Error('The TSV must match the search');
  const families = [];
  for (const [id, row] of rows) {
    const { zone, from, through, eligible, options } = row;
    if (profiles && !profiles.has(id)) throw Error('Missing TSV entry for ' + id);
    if (!Array.isArray(options) || eligible !== options.length || typeof zone !== 'string' || !zone)
      throw Error('Incomplete family result for ' + id);
    const dateFor = new Intl.DateTimeFormat('sv-SE', { timeZone: zone }).format;
    const first = new Date(instant(from + 'T00:00:00Z'));
    first.setUTCDate(first.getUTCDate() + search.days - 1);
    if (from !== dateFor(Date.parse(search.asOf)) || through !== first.toISOString().slice(0, 10))
      throw Error('Invalid date range for ' + id);
    families.push({ id, ...profiles?.get(id), zone, from, through,
      options: options.map((x, i) => option(x, i + 1, row, dateFor)) });
  }
  const text = value => typeof value === 'string' ? value : undefined;
  const map = search.walkingMap;
  return { asOf: search.asOf, families, credits: credits == null ? [] : citations(credits),
    availability: text(search.availability?.attribution), walkingMap: map && {
      attribution: text(map.attribution), notice: text(map.notice), terms: page(map.terms) } };
}

if (process.argv[1] && pathToFileURL(process.argv[1]).href === import.meta.url) {
  try {
    const { positionals, values } = parseArgs({ allowPositionals: true,
      options: { profiles: { type: 'string' }, credits: { type: 'string' } } });
    if (positionals.length !== 1)
      throw Error('Usage: node tools/families/browse.mjs search.json [--profiles families.tsv] [--credits credits.json] > outings.html');
    const read = path => readFileSync(path, 'utf8');
    const data = browse(JSON.parse(read(positionals[0])), values.profiles && read(values.profiles),
      values.credits && JSON.parse(read(values.credits)));
    process.stdout.write(browsePage(data));
  } catch (error) {
    console.error(error.message);
    process.exitCode = 2;
  }
}
