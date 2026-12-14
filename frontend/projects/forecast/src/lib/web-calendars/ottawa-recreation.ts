import { addDays } from '../search/intent';
import type { SearchEvent } from '../search/event-index';
import { label, listing, localInstant, object, unavailable } from './calendar-facts';
import type { Provider } from './public-feeds';

// Compare the publisher's required credit with the text displayed in Discover.
// A change in terms requires review before showing the new data.
const credits = [
  'Compiled data © Patrick Gaskin. https://github.com/ottrec/scraper',
  'Facility information and schedules © City of Ottawa. https://ottawa.ca/en/recreation-and-parks/facilities/place-listing',
  'Address data © Patrick Gaskin.',
];

function rows(value: unknown, limit: number): unknown[] {
  if (!Array.isArray(value) || value.length > limit) throw new Error('Incomplete Ottawa calendar');
  return value;
}

function day(value: unknown) {
  return typeof value === 'string' &&
    /^\d{4}-\d{2}-\d{2}$/.test(value) &&
    Number.isFinite(Date.parse(value)) &&
    addDays(value, 0) === value
    ? value
    : undefined;
}

const weekdays = ['sunday', 'monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday'];
const months =
  'January February March April May June July August September October November December'.split(
    ' ',
  );

// Only recognize flat lists of dated changes in opening hours. Suppress the
// entire schedule from the first change on, and skip ambiguous notices entirely.
// Never render or insert publisher HTML, even into a detached document.
function firstChange(html: string | undefined, first: string) {
  if (html === '') return '9999-12-31';
  if (!html || html.length > 6000) return;
  const lines = html
    .replace(/<\/?(?:strong|span)>/gi, ' ')
    .replace(/\s+/g, ' ')
    .trim()
    // A change to a separate holiday timetable ends the regular schedule.
    .replace(
      /\s*<ul> *<li> *See (?:Winter|March|Spring) Break schedule\.? *<\/li> *<\/ul> *(?=<\/li>)/gi,
      ', closed',
    );
  if (!/^<ul>\s*<li>[^<>]+<\/li>(?:\s*<li>[^<>]+<\/li>)*\s*<\/ul>$/i.test(lines)) return;
  let earliest = '9999-12-31';
  for (const line of lines.matchAll(/<li>([^<>]+)<\/li>/gi)) {
    const match =
      /^(?:([A-Za-z]+), )?([A-Za-z]+) (\d{1,2})(?: (?:to|and) (?:[A-Za-z]+, )?(?:[A-Za-z]+ )?\d{1,2})?, (?:closed|(?:\d{1,2}(?::\d{2})? [ap]m|noon) to (?:\d{1,2}(?::\d{2})? [ap]m|noon))\.?$/i.exec(
        line[1].trim().replace(/ ,/g, ','),
      );
    if (!match) return;
    const month = months.indexOf(match[2]) + 1;
    const year = Number(first.slice(0, 4)) + Number(first.slice(5, 7) === '12' && month === 1);
    const date = day(year + '-' + String(month).padStart(2, '0') + '-' + match[3].padStart(2, '0'));
    if (
      !date ||
      date <= first ||
      (match[1] && weekdays[new Date(date).getUTCDay()] !== match[1].toLowerCase())
    )
      return;
    if (date < earliest) earliest = date;
  }
  return earliest;
}

export const ottawaRecreation: Provider = {
  name: 'OttRec',
  url: 'https://data.ottrec.ca/export/latest.json',
  accept: 'application/json',
  parse(data, window) {
    const source = object(data);
    const attribution = rows(source['attribution'], credits.length).map(
      (entry) => object(entry)['text'],
    );
    if (window.zone !== 'America/Toronto' || !credits.every((text) => attribution.includes(text)))
      throw new Error('Review Ottawa calendar');
    const notes = new Map<number, string>();
    for (const record of rows(source['html'], 1500)) {
      const { id, html } = object(record);
      if (typeof id !== 'number' || notes.has(id) || typeof html !== 'string')
        throw new Error('Invalid Ottawa notes');
      notes.set(id, html);
    }
    if (notes.get(0) !== '') throw new Error('Unknown Ottawa notices');
    const errors = new Set(
      rows(source['error'], 1000).map((error) => object(error)['facilityUrl']),
    );
    if (errors.has(undefined) || errors.has(null)) throw new Error('Unidentified schedule error');
    const previous = addDays(window.first, -1);
    const cutoffs = new Map([...notes].map(([id, html]) => [id, firstChange(html, window.first)]));
    const facilities = new Map<string, { venue: string; cutoff: string; expires: number }>();
    const seen = new Set<string>();
    let fresh = false;
    for (const item of rows(source['facility'], 500)) {
      const { url, name, scrapedAt, notificationsHtmlId, specialHoursHtmlId } = object(item);
      if (
        typeof url !== 'string' ||
        !/^https:\/\/ottawa\.ca\/en\/recreation-and-parks\/facilities\/place-listing\/[a-z0-9-]+$/.test(
          url,
        )
      )
        continue;
      if (seen.has(url)) throw new Error('Conflicting Ottawa facilities');
      seen.add(url);
      if (scrapedAt !== window.first && scrapedAt !== previous) continue;
      fresh = true;
      if (errors.has(url) || notificationsHtmlId !== 0 || typeof specialHoursHtmlId !== 'number')
        continue;
      const venue = label(name, 160);
      const cutoff = cutoffs.get(specialHoursHtmlId);
      const stamp = localInstant(scrapedAt + 'T00:00', window.zone);
      if (!venue || !cutoff || !stamp) continue;
      const expires = Date.parse(stamp) + 48 * 60 * 60_000;
      if (expires > window.now) facilities.set(url, { venue, cutoff, expires });
    }
    if (!fresh) throw new Error('Outdated Ottawa schedules');
    const dates = Array.from({ length: window.days }, (_, index) => {
      const date = addDays(window.first, index);
      return { date, weekday: weekdays[new Date(date).getUTCDay()] };
    });
    const events: SearchEvent[] = [];
    let expiresAt = Infinity;
    for (const item of rows(source['activity'], 9000)) {
      const row = object(item);
      const url = row['facilityUrl'];
      const facility = typeof url === 'string' ? facilities.get(url) : undefined;
      const exceptions = row['exceptionsHtmlId'];
      const cutoff = typeof exceptions === 'number' && cutoffs.get(exceptions);
      if (!facility || !cutoff) continue;
      const from = day(row['startDate']);
      const through = day(row['endDate']);
      const title = label(row['rawActivity'], 160);
      const { startTime, endTime, weekday } = row;
      if (
        !from ||
        !through ||
        from > through ||
        !title ||
        unavailable(row['name']) ||
        typeof startTime !== 'string' ||
        typeof endTime !== 'string' ||
        !/^\d{2}:\d{2}$/.test(startTime) ||
        !/^\d{2}:\d{2}$/.test(endTime) ||
        endTime <= startTime
      )
        continue;
      for (const entry of dates) {
        if (
          (weekday !== entry.date && weekday !== entry.weekday) ||
          entry.date < from ||
          entry.date > through ||
          entry.date >= facility.cutoff ||
          entry.date >= cutoff
        )
          continue;
        const event = listing(
          {
            provider: 'OttRec',
            title,
            url,
            venue: facility.venue + ' · Ottawa',
            start: entry.date + 'T' + startTime,
            end: entry.date + 'T' + endTime,
            category: 'Recreation',
            audience:
              row['reservationRequired'] === true
                ? 'Check reservations and age limits'
                : 'Check admission and age limits',
          },
          window,
        );
        if (!event) continue;
        expiresAt = Math.min(expiresAt, facility.expires);
        events.push(event);
        if (events.length > 6000) throw new Error('Ottawa schedule too large');
      }
    }
    return { events, expiresAt };
  },
};
