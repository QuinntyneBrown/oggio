import type { SearchEvent } from '../search/event-index';
import type { PublicCollection } from './calendar-client';
import { calendarWindow, distinct, label, listing, object, publicLink } from './calendar-facts';

export interface TorontoFile {
  toronto: string;
  now: number;
  days: 7 | 30;
}

function invalid(): never {
  throw new Error('Missing, incomplete or outdated city calendar');
}

// Paired with TorontoCalendar.Create. Expand sessions in the file worker. Source
// links are restricted to the two municipal calendars even on a shared static host.
export function readToronto({ toronto, now, days }: TorontoFile): PublicCollection {
  const data = object(JSON.parse(toronto));
  const published = data['asOf'];
  const count = data['count'];
  const groups = data['events'];
  const checked =
    typeof published === 'string' && /(?:Z|[+-]\d\d:\d\d)$/.test(published)
      ? Date.parse(published)
      : NaN;
  const expiresAt = checked + 48 * 3600_000;
  if (
    data['version'] !== 1 ||
    !Number.isFinite(checked) ||
    checked > now + 300_000 ||
    now >= expiresAt ||
    typeof count !== 'number' ||
    !Number.isSafeInteger(count) ||
    count < 1 ||
    count > 48000 ||
    !Array.isArray(groups) ||
    groups.length > count
  )
    return invalid();
  const range = calendarWindow(now, days, 'America/Toronto');
  const events: SearchEvent[] = [];
  let seen = 0;
  for (const group of groups) {
    const block = object(group);
    const details = object(block['details']);
    const times = block['times'];
    const { title, venue, price, category, provider, minAge, maxAge, audience } = details;
    const url = publicLink(details['url']);
    if (
      !url ||
      !Array.isArray(times) ||
      !times.length ||
      !label(title) ||
      !label(venue) ||
      !label(audience, 100) ||
      typeof minAge !== 'number' ||
      !Number.isSafeInteger(minAge) ||
      typeof maxAge !== 'number' ||
      !Number.isSafeInteger(maxAge) ||
      minAge < 0 ||
      maxAge > 120 ||
      minAge > maxAge ||
      (price !== 0 && price !== null) ||
      (provider !== 'Toronto recreation' && provider !== 'Toronto Public Library')
    )
      return invalid();
    const host = provider === 'Toronto recreation' ? 'www.toronto.ca' : 'tpl.bibliocommons.com';
    if (new URL(url).hostname !== host) return invalid();
    for (const time of times) {
      if (++seen > count || !Array.isArray(time) || time.length !== 2) return invalid();
      const [start, end] = time;
      if (
        ![start, end].every(
          (value) =>
            typeof value === 'string' &&
            /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}-0[45]:00$/.test(value) &&
            Number.isFinite(Date.parse(value)),
        ) ||
        Date.parse(end) <= Date.parse(start)
      )
        return invalid();
      const event = listing({ provider, title, venue, category, url, start, end, price }, range);
      if (event) events.push({ ...event, minAge, maxAge, audience: label(audience, 100) });
    }
  }
  if (seen !== count) return invalid();
  return {
    area: 'Toronto',
    sources: ['Toronto recreation', 'Toronto Public Library'],
    events: distinct(events),
    failed: [],
    limited: [],
    days,
    first: range.first,
    asOf: new Date(now).toISOString(),
    received: now,
    expiresAt,
    timeZone: range.zone,
    travel: '',
    travelLimit: 0,
  };
}
