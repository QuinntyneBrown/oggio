import type { SearchEvent } from '../search/event-index';
import {
  label,
  listing,
  localInstant,
  object,
  publicLink,
  type CalendarWindow,
} from './calendar-facts';

// User-saved Has Things JSON only. Never request a feed, follow a ticket URL,
// import weather data or send a listing to the server.
const provider = 'Has Things';

function venueFor(name: unknown, ticket: unknown) {
  const venue = label(name);
  const seller = publicLink(ticket);
  if (!venue || !seller || venue.toLowerCase().includes('mississauga')) return venue;
  const url = new URL(seller);
  // Several Mississauga rooms are simply called "The Theatre". Use the
  // municipality in a published ticket path, never the feed's metro name.
  return url.hostname === 'www.ticketmaster.ca' &&
    /-mississauga-ontario-\d{2}-\d{2}-\d{4}\/event\/[A-Z0-9]+$/i.test(url.pathname)
    ? venue + ' · Mississauga'
    : venue;
}

function genreLabels(tags: unknown) {
  if (!Array.isArray(tags)) return [];
  return tags.slice(0, 10).flatMap((value) => {
    const tag = object(value);
    const text = tag['kind'] === 'genre' ? label(tag['label'], 60) : null;
    return text ? [text] : [];
  });
}

export function savedShows(input: unknown, range: CalendarWindow) {
  const data = object(input);
  const city = object(data['city']);
  const source = city['url'];
  if (typeof source !== 'string' || !/^https:\/\/[a-z0-9-]{1,45}\.hasthings\.com$/.test(source))
    return undefined;

  const rights = object(data['license']);
  const items = data['items'];
  const generated = localInstant(data['generatedAt'], range.zone);
  const until = generated ? Date.parse(generated) + 48 * 3600_000 : NaN;
  const span = data['windowDays'];
  if (
    city['countryCode'] !== 'CA' ||
    city['timezone'] !== range.zone ||
    rights['name'] !== 'ODbL 1.0' ||
    rights['url'] !== 'https://opendatacommons.org/licenses/odbl/1-0/' ||
    rights['attribution'] !== 'Data: Has Things (hasthings.com)' ||
    !Array.isArray(items) ||
    items.length > 1000 ||
    items.length !== data['count'] ||
    typeof data['truncated'] !== 'boolean' ||
    typeof span !== 'number' ||
    !Number.isSafeInteger(span) ||
    span < 1 ||
    span > 60 ||
    !Number.isFinite(until) ||
    until <= range.now ||
    until > range.now + 48 * 3600_000 + 300_000
  )
    throw new Error('Invalid or expired event file');

  const events: SearchEvent[] = [];
  const cancelled = new Set(
    items
      .map(object)
      .filter((item) => item['status'] !== 'scheduled')
      .map((item) => item['id']),
  );
  for (const raw of items) {
    const row = object(raw);
    const url = publicLink(row['url']);
    const link = url ? new URL(url) : null;
    const timed = row['startTimeKnown'];
    const start = localInstant(row['startsAt'], range.zone);
    if (
      !label(row['id'], 80) ||
      cancelled.has(row['id']) ||
      link?.origin !== source ||
      !/^\/events\/(?:[a-zA-Z0-9_-]|%[8-9a-fA-F][\da-fA-F])+$/.test(link.pathname) ||
      link.search ||
      link.hash ||
      typeof timed !== 'boolean' ||
      !start
    )
      continue;
    const age = label(row['ageRestriction'], 60);
    const event = listing(
      {
        provider,
        url,
        start: timed ? start : start.slice(0, 10),
        dateOnly: !timed,
        end: timed ? row['endsAt'] : null,
        title: row['title'],
        category: row['category'],
        venue: venueFor(object(row['venue'])['name'], row['ticketUrl']),
        audience: age,
        ageRange: age === 'All ages' ? undefined : age,
      },
      range,
    );
    if (event) events.push({ ...event, interests: genreLabels(row['tags']) });
  }
  return { events, until, limited: data['truncated'] || span < range.days };
}
