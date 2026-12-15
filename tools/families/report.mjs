import { createHash } from 'node:crypto';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { compare, instant, shortlistIndices } from './compare.mjs';

const profileKeys = 'id family home adults ages mode minutes days earliest latest admission interests goal';
const eventKeys = 'title venue publisherVenue start end registerBy source provider minutes price low high minAge maxAge audience note confidence verifiedAt publisherUpdatedAt donationRequested';
const fields = (row, keys) => Object.fromEntries(keys.split(' ').filter(key => row?.[key] != null &&
  ['string', 'number', 'boolean'].includes(typeof row[key])).map(key => [key, row[key]]));

export function page(value) {
  if (typeof value !== 'string' || !URL.canParse(value)) return;
  const u = new URL(value);
  if (u.protocol === 'https:' && !u.username && !u.password && !u.port) return u.href;
}

// This small projection is the only part of a downloaded result that travels
// with a report. Keep private paths, raw listings and request logs out.
export function event(x) {
  if (!x) return;
  const e = { ...fields(x, eventKeys), url: page(x.url), organizer: page(x.organizerUrl) };
  if (x.venueCalendarUrl) e.venueCalendar = page(x.venueCalendarUrl);
  const interests = x.matched ?? x.interests;
  if (Array.isArray(interests)) e.interests = interests.filter(v => typeof v === 'string');
  if (x.ticketQuote) e.quote = fields(x.ticketQuote, 'minimum maximum extras');
  if (x.facility) e.facility = { ...fields(x.facility, 'status confirmedIndoor checkedAt'), page: page(x.facility.page) };
  if (x.supervision) e.supervision = { ...fields(x.supervision, 'caregiversToPlanFor'), page: page(x.supervision.evidence) };
  if (x.startConflict) e.conflict = { ...fields(x.startConflict, 'otherStart'), page: page(x.startConflict.page) };
  if (x.corroboration) e.secondSource = page(x.corroboration.page);
  if (x.earlierPart) e.earlier = { ...fields(x.earlierPart, 'title start'), url: page(x.earlierPart.url) };
  if (x.trip) e.trip = fields(x.trip, 'travelMinutes leaveBy homeAt');
  if (x.programmeWindow && x.end == null) {
    const { start, end } = x.programmeWindow;
    if (instant(start) > instant(x.start) || instant(x.start) >= instant(end) ||
        Date.parse(end) - Date.parse(start) > 86400000) throw Error('Invalid programme hours');
    e.programmeWindow = { start, end };
  }
  if (Number.isSafeInteger(x.walking?.usualMinutes) && x.walking.usualMinutes > 0) {
    const { usualMinutes, pathMinutes } = x.walking;
    e.walking = { usualMinutes, pathMinutes: Number.isSafeInteger(pathMinutes) && pathMinutes > 0 ? pathMinutes : null };
  }
  return e;
}

function suggestions(options) {
  return shortlistIndices(options).map(i => event(options[i]));
}

function backup(row, delay, asOf) {
  const earlier = row.earlierChoice;
  if (delay == null && row.backup == null && earlier == null) return;
  const invalid = () => { throw Error('Invalid backup for ' + row.id); };
  if (!Number.isSafeInteger(delay) || delay < 0 || delay > 240) invalid();
  if (row.backup == null && earlier == null) return { delay };
  if (row.backup != null && earlier != null) invalid();
  // A supplemental choice must refer to the same ranked search. Never
  // import a second event or link from a copied backup object.
  const { rank, option } = row.backup ?? earlier;
  const selected = row.options[rank - 1];
  if (!Number.isSafeInteger(rank) || rank < 2 || !selected ||
      ['title', 'venue', 'start', 'end', 'url'].some(k => selected[k] !== option?.[k])) invalid();
  const departure = o => o.trip?.leaveBy ? Date.parse(o.trip.leaveBy) : Date.parse(o.start) - 60000 * o.minutes;
  if (earlier != null) {
    const { leaveBy, fallbackLeaveBy } = earlier;
    if (typeof leaveBy !== 'string' || typeof fallbackLeaveBy !== 'string' ||
        Date.parse(leaveBy) !== departure(selected) || Date.parse(fallbackLeaveBy) !== departure(row.options[0]) ||
        Date.parse(leaveBy) < Date.parse(asOf) + 86400000 ||
        Date.parse(fallbackLeaveBy) - Date.parse(leaveBy) < delay * 60000) invalid();
    return { delay, earlier: { rank, leaveBy, fallbackLeaveBy, event: event(selected) } };
  }
  const { decisionAt, leaveBy } = row.backup;
  if (typeof decisionAt !== 'string' || typeof leaveBy !== 'string' ||
      Date.parse(decisionAt) !== departure(row.options[0]) || Date.parse(leaveBy) !== departure(selected) ||
      Date.parse(leaveBy) - Date.parse(decisionAt) < delay * 60000) invalid();
  return { delay, rank, decisionAt, leaveBy, event: event(selected) };
}

function summarized({ results, ...summary }, references) {
  const started = references.flatMap(x => x.families).flatMap(f => f.reference)
    .filter(choice => Date.parse(choice.start) <= Date.parse(summary.asOf)).length;
  return { ...summary, started };
}

function observations(references, asOf, refresh) {
  const panels = [];
  const seconds = [];
  for (const ref of references) {
    if (ref.through != null && !(Date.parse(ref.through) <= Date.parse(asOf)))
      throw Error('Reference closed after this search or has invalid timing');
    if (ref.through != null && refresh && Date.parse(ref.through) > Date.parse(refresh))
      throw Error('Reference closed after the refresh started');
    if (ref.first != null && !(Date.parse(ref.first) <= Date.parse(ref.through)))
      throw Error('Invalid research window');
    const panel = { ...fields(ref, 'first through seconds'), size: ref.families.length };
    if (Array.isArray(ref.research)) panel.queries = ref.research.map(q => fields(q, 'purpose criterion start'));
    panels.push(panel);
    for (const family of ref.families) {
      if (family.seconds == null) continue;
      if (!Number.isFinite(family.seconds) || family.seconds < 0) throw Error('Invalid family duration');
      seconds.push(family.seconds);
    }
  }
  return { panels, timed: seconds.length, minimum: seconds.length ? Math.min(...seconds) : null,
    total: seconds.reduce((a, b) => a + b, 0) };
}

function measurement(value, asOf) {
  if (!value) return;
  if (value.asOf != null && value.asOf !== asOf || value.start != null && !(Date.parse(value.start) <= Date.parse(asOf)))
    throw Error('Measurement belongs to another search');
  const traffic = fields(value.traffic, 'Hosts Requests Policies Conditional NotModified Responses BodyBytes UnknownSize');
  const counters = { ...fields(value, 'exit seconds'), ...traffic };
  const health = fields(value.health, 'ok failed missing partial empty drop');
  if (Object.values({ ...counters, ...health }).some(x => !Number.isFinite(x) || x < 0)) throw Error('Invalid measurement');
  return { ...fields(value, 'start seconds exit revision'), traffic,
    health, raw: fields(value.raw, 'in_calendar uniqueInCalendar') };
}

// A retry is a separate observation of the same families and local date range.
// Compare choices individually so a new match cannot hide a different loss.
function recheck(retry, read, refs, search, rows) {
  if (!retry) return;
  const next = read(retry.search);
  const measured = retry.measurement ? measurement(read(retry.measurement), next.asOf) : undefined;
  if (!(Date.parse(next.asOf) > Date.parse(search.asOf)) ||
      measured?.start && Date.parse(measured.start) < Date.parse(search.asOf))
    throw Error('Retry must follow the original search');
  const result = compare(next, refs);
  if (result.candidates !== rows.length || next.days !== search.days) throw Error('Different retry sample');
  const families = new Map(next.families.map(f => [f.id, f]));
  const byId = new Map(result.results.map(f => [f.id, f.checks]));
  let gained = 0, lost = 0;
  for (const row of rows) {
    if (['zone', 'from', 'through'].some(k => row[k] !== families.get(row.id)[k]))
      throw Error('Different retry date range for ' + row.id);
    const checks = byId.get(row.id);
    for (const [i, pick] of row.picks.entries()) {
      if (Boolean(checks[i].rank) === Boolean(pick.check.rank)) continue;
      pick.retry = checks[i];
      if (checks[i].rank) gained++;
      else lost++;
    }
  }
  return { ...fields(retry, 'change'), gained, lost, score: summarized(result, refs), measurement: measured };
}

export function citations(values) {
  const seen = new Set();
  return values.map(row => {
    const address = page(row?.address);
    const label = typeof row?.label === 'string' && row.label.trim();
    const summary = row?.summary;
    if (!address || address.length > 2048 || seen.has(address) || !label || label.length > 72 ||
        (summary != null && (typeof summary !== 'string' || summary.length > 300)))
      throw Error('Invalid or duplicate evidence link');
    seen.add(address);
    return summary?.trim() ? { address, label, summary: summary.trim() } : { address, label };
  });
}

// Review notes may cite admissions, access or age rules. Keep them on the
// reviewed occurrence, out of the importer, comparison and suggestions.
function evidenceIndex(source) {
  if (!source || typeof source !== 'object' || Array.isArray(source)) throw Error('Invalid evidence index');
  return new Map(Object.entries(source).map(([key, values]) => {
    if (!key.trim() || key.length > 128 || !Array.isArray(values) || !values.length || values.length > 4)
      throw Error('Supply one to four links per evidence key');
    return [key, citations(values)];
  }));
}

function reviewed(choice, evidence, arrival) {
  const e = event(choice);
  const links = evidence.get(choice?.ref);
  if (e && links) e.reading = links;
  // The reviewed trip can exist without a matching calendar listing.
  // Use its own times and never infer a finish from programme hours.
  if (e && arrival != null && e.minutes != null) {
    if (!Number.isSafeInteger(e.minutes) || e.minutes < 1 || e.minutes > 240)
      throw Error('Invalid reviewed travel time');
    function shift(value, minutes) {
      return new Date(Date.parse(instant(value)) + minutes * 60000).toISOString();
    }
    e.reviewTrip = { leaveBy: shift(e.start, -e.minutes - arrival), arrival };
    if (e.end != null) {
      if (instant(e.end) <= instant(e.start)) throw Error('Invalid reviewed finish');
      e.reviewTrip.homeAt = shift(e.end, e.minutes);
    }
  }
  return e;
}

function optional(files, profiles, evidence, arrival) {
  const extras = new Map();
  for (const file of files) {
    for (const [id, row] of Object.entries(file)) {
      if (!profiles.has(id) || extras.has(id)) throw Error('Unknown or duplicate extra for ' + id);
      if (!row.optional?.title && !(page(row.url) && row.when)) throw Error('Invalid advice for ' + id);
      extras.set(id, { ...fields(row, 'kind when'), url: page(row.url), event: reviewed(row.optional, evidence, arrival) });
    }
  }
  return extras;
}

// Call the same comparator as the CLI, after the full search has finished.
// Retain the original search for the next comparison, never a retry.
export function study(manifest, read = value => value) {
  if (!Array.isArray(manifest.rounds) || !manifest.rounds.length) throw Error('Supply at least one round');
  const baseline = manifest.baseline ? read(manifest.baseline) : null;
  const evidence = evidenceIndex(manifest.evidence == null ? {} : read(manifest.evidence));
  const profiles = new Map();
  const rounds = [];
  let fixed, previous, fingerprint;
  for (const row of manifest.rounds) {
    const search = read(row.search);
    if (!Number.isFinite(Date.parse(search.asOf))) throw Error('Missing search time');
    const last = rounds.at(-1)?.retry?.score ?? previous;
    if (last && Date.parse(search.asOf) < Date.parse(last.asOf)) throw Error('Sort rounds by search time');
    const refs = row.references.map(path => read(path));
    const result = compare(search, refs);
    if (result.assessed !== result.candidates) throw Error('Supply references for every family');
    const families = new Map(search.families.map(f => [f.id, f]));
    const checks = new Map(result.results.map(f => [f.id, f.checks]));
    const observationsById = new Map();
    for (const [index, group] of refs.entries()) {
      if (group.profiles_sha256) {
        fingerprint ??= group.profiles_sha256;
        if (group.profiles_sha256 !== fingerprint) throw Error('Different profile file');
      }
      for (const family of group.families) {
        const profile = fields(family, profileKeys);
        if (!previous) profiles.set(family.id, profile);
        if (JSON.stringify(profile) !== JSON.stringify(profiles.get(family.id)))
          throw Error('Different family profile for ' + family.id);
        observationsById.set(family.id, { family, panel: index });
      }
    }
    if (profiles.size !== families.size) throw Error('Missing families in this round');
    const arrival = row.reviewArrivalMinutes;
    if (arrival != null && (!Number.isSafeInteger(arrival) || arrival < 0 || arrival > 240))
      throw Error('Invalid arrival allowance for reviewed choices');
    const extras = optional((row.extras ?? []).map(path => read(path)), profiles, evidence, arrival);
    const rows = Array.from(profiles.keys(), id => {
      const actual = families.get(id);
      const { family, panel } = observationsById.get(id);
      const observations = checks.get(id);
      const picks = family.reference.map((choice, i) => {
        const check = observations[i];
        const rank = check.rank ?? check.originalRank ?? check.organizerRank ?? check.unconfirmedEndRank;
        return { event: reviewed(choice, evidence, arrival), check, actual: rank ? event(actual.options[rank - 1]) : undefined };
      });
      return { id, panel, ...fields(family, 'judgement seconds checked'),
        ...fields(actual, 'from through zone eligible'), picks, extra: extras.get(id),
        suggestions: suggestions(actual.options), backup: backup(actual, search.backupMinutes, search.asOf) };
    });
    fixed ??= refs;
    const score = summarized(result, refs);
    const measured = row.measurement ? measurement(read(row.measurement), search.asOf) : undefined;
    rounds.push({
      ...fields(row, 'change note'), ...fields(search, 'asOf days listings'), rows, score,
      walkingMap: search.walkingMap && {
        ...fields(search.walkingMap, 'attribution notice'), terms: page(search.walkingMap.terms),
      },
      timing: observations(refs, search.asOf, measured?.start),
      before: baseline ? summarized(compare(baseline, refs), refs) : undefined,
      previous: previous ? summarized(compare(previous, refs), refs) : undefined,
      fixed: fixed === refs ? score : summarized(compare(search, fixed), fixed),
      measurement: measured,
      retry: recheck(row.retry, read, refs, search, rows),
    });
    previous = search;
  }
  const result = { profiles: Array.from(profiles.values()), rounds };
  if (manifest.credits != null) {
    const rows = read(manifest.credits);
    if (!Array.isArray(rows)) throw Error('Supply credits as an array of source links');
    result.credits = citations(rows);
  }
  return result;
}

const asset = path => readFileSync(new URL('./report/' + path, import.meta.url), 'utf8').replace(/\r\n?/g, '\n');
const hash = source => createHash('sha256').update(source).digest('base64');

// Use the project's licensed local typefaces when installed. Offline and
// dependency-free checkouts use system fonts and make no network requests.
function fonts(base) {
  let css = '', licenses = '';
  for (const [dir, family] of [['dm-sans', 'DM Sans'], ['fredoka', 'Fredoka']]) {
    const file = new URL(dir + '/files/' + dir + '-latin-wght-normal.woff2', base);
    const license = new URL(dir + '/LICENSE', base);
    if (!existsSync(file) || !existsSync(license)) continue;
    css += "@font-face{font-family:'" + family + "';font-style:normal;font-weight:300 700;font-display:swap;src:url(data:font/woff2;base64," +
      readFileSync(file).toString('base64') + ") format('woff2')}\n";
    const words = readFileSync(license, 'utf8').replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;');
    licenses += '<details><summary>' + family + ' license</summary><pre>' + words + '</pre></details>';
  }
  return { css, licenses };
}

function documentFor(data, browse, fontBase = new URL('../../frontend/node_modules/@fontsource-variable/', import.meta.url)) {
  const { css, licenses } = fonts(fontBase);
  const styles = css + asset('styles.css') + (browse ? asset('browse.css') : '');
  const client = asset('shared.js') + (browse ? asset('filter.cjs') + asset('browse.js') : asset('client.js'));
  const embedded = JSON.stringify(data).replace(/[<>&\u2028\u2029]/gu,
    char => '\\u' + char.charCodeAt(0).toString(16).padStart(4, '0'));
  const substitutions = { styles, client, embedded, licenses, cssHash: hash(styles), jsHash: hash(client) };
  return asset(browse ? 'browse.html' : 'index.html').replace(/\{\{(\w+)\}\}/g, (_, key) => substitutions[key]);
}

export const report = (data, fontBase) => documentFor(data, false, fontBase);
export const browsePage = (data, fontBase) => documentFor(data, true, fontBase);

export function loadStudy(file) {
  const read = name => JSON.parse(readFileSync(name, 'utf8'));
  return study(read(file), name => read(resolve(dirname(file), name)));
}

if (process.argv[1] && pathToFileURL(process.argv[1]).href === import.meta.url) {
  try {
    const [file, ...extra] = process.argv.slice(2);
    if (!file || extra.length) throw Error('Usage: node tools/families/report.mjs study.json > report.html');
    process.stdout.write(report(loadStudy(file)));
  } catch (error) {
    console.error(error.message);
    process.exitCode = 2;
  }
}
