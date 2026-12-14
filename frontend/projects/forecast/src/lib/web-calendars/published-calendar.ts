import type { SearchEvent } from '../search/event-index';
import type { PublicCollection } from './calendar-client';
import { calendarWindow, distinct, label, listing, object, publicLink } from './calendar-facts';

export const libraries = {
  brampton: { provider: 'Brampton Library', host: 'bramlib.libnet.info' },
  oakville: { provider: 'Oakville Public Library', host: 'attend.opl.on.ca' },
  hamilton: { provider: 'Hamilton Public Library', host: 'events.hpl.ca' },
  ajax: { provider: 'Ajax Public Library', host: 'ajaxlibrary.libnet.info' },
  cambridge: { provider: 'Cambridge Public Library', host: 'ideaexchange.libnet.info' },
  middlesex: { provider: 'Middlesex County Library', host: 'middlesex.libnet.info' },
  waterloo: { provider: 'Waterloo Public Library', host: 'calendar.wpl.ca' },
} as const;

export type Library = keyof typeof libraries;
export type CalendarKey = Library | 'city';

export interface PublishedFile {
  published: string;
  key?: CalendarKey;
  now: number;
  days: 7 | 30;
}

function invalid(): never {
  throw new Error('Missing, incomplete or outdated city calendar');
}

// Paired with CalendarExport.Create. Expand sessions in a worker and restrict
// every link to the provider selected by the visitor, even on a shared host.
export function readPublished({
  published: text,
  key = 'city',
  now,
  days,
}: PublishedFile): PublicCollection {
  if (key !== 'city' && !Object.hasOwn(libraries, key)) return invalid();
  const library = key === 'city' ? undefined : libraries[key];
  const data = object(JSON.parse(text));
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
    count < (library ? 0 : 1) ||
    count > (library ? 500 : 48000) ||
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
      typeof provider !== 'string' ||
      (library
        ? provider !== library.provider
        : provider !== 'Toronto recreation' && provider !== 'Toronto Public Library')
    )
      return invalid();
    const host =
      library?.host ??
      (provider === 'Toronto recreation' ? 'www.toronto.ca' : 'tpl.bibliocommons.com');
    const link = new URL(url);
    if (
      link.hostname !== host ||
      (library && (!/^\/event\/\d{1,12}$/.test(link.pathname) || link.search || link.hash))
    )
      return invalid();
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
    area: library?.provider ?? 'Toronto',
    sources: library ? [library.provider] : ['Toronto recreation', 'Toronto Public Library'],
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
