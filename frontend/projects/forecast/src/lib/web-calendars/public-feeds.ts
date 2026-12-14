import { fold } from '../search/topics';
import { addDays } from '../search/intent';
import type { SearchEvent } from '../search/event-index';
import type { Area } from './areas';
import {
  listing,
  label,
  localInstant,
  object,
  publicLink,
  unavailable,
  type CalendarWindow,
  type CalendarPage,
} from './calendar-facts';

export interface Provider {
  name: string;
  url: string;
  accept: string;
  parse: (data: unknown, window: CalendarWindow) => Omit<CalendarPage, 'provider'>;
}

function entries(value: unknown): unknown[] {
  if (!Array.isArray(value) || value.length > 6000) throw new Error('Incomplete calendar');
  return value;
}

// Only a publisher-supplied province can distinguish these Canadian names.
const ambiguous = new Set([
  'Richmond',
  'Dorchester',
  'Melbourne',
  'Glencoe',
  'Aylmer',
  'Armstrong',
  'Sackville',
]);
function inRegion(area: Area, city: string | null, province: unknown, country: unknown) {
  const clean = (value: unknown) => fold(label(value, 80) ?? '').replace(/^ca /, '');
  if (country != null && !['ca', 'can', 'canada'].includes(clean(country))) return false;
  if (province == null) return !city || !ambiguous.has(city);
  return area.provinces.includes(clean(province));
}

export function artsCalendar(area: Area): Provider {
  const cities = area.cities.map((city) => JSON.stringify(city)).join(',');
  // No arbitrary SPARQL, user search input, model output, coordinates or profile data.
  const query = [
    'PREFIX s: <http://schema.org/> PREFIX x: <http://www.w3.org/2001/XMLSchema#>',
    'SELECT DISTINCT ?name ?start ?end ?venue ?city ?region ?country ?url ?status ?mode ?free ?age WHERE {',
    '?e a s:Event; s:startDate ?start; s:name ?name; s:location ?v; s:url ?url .',
    '?v s:address ?a; s:name ?venue . ?a s:addressLocality ?city .',
    'FILTER(?start>NOW() && ?start<NOW()+"P31D"^^x:duration && STR(?city) IN (' + cities + '))',
    'OPTIONAL { ?a s:addressCountry ?country } OPTIONAL { ?a s:addressRegion ?region }',
    'FILTER(!BOUND(?country) || LCASE(STR(?country)) IN ("canada","ca","can"))',
    'OPTIONAL { ?e s:endDate ?end } OPTIONAL { ?e s:eventStatus ?status } OPTIONAL { ?e s:typicalAgeRange ?age }',
    'OPTIONAL { ?e s:eventAttendanceMode ?mode } OPTIONAL { ?e s:isAccessibleForFree ?free }',
    '} ORDER BY ?start LIMIT 2200',
  ].join(' ');
  return {
    name: 'Artsdata',
    url: 'https://query.artsdata.ca/query?query=' + encodeURIComponent(query),
    accept: 'application/sparql-results+json',
    parse(data, window) {
      const rows = entries(object(object(data)['results'])['bindings']);
      const accepted = new Map<string, { event: SearchEvent; english: boolean }>();
      const closed = new Set<string>();
      for (const row of rows) {
        const binding = (key: string) => object(object(row)[key]);
        const value = (key: string) => binding(key)['value'];
        const city = label(value('city'), 65);
        const venue = label(value('venue'), 150);
        const title = label(value('name'));
        const url = publicLink(value('url'));
        if (
          !city ||
          !area.cities.includes(city) ||
          !venue ||
          !title ||
          !url ||
          !inRegion(area, city, value('region'), value('country'))
        )
          continue;
        const start = localInstant(value('start'), window.zone);
        if (!start) continue;
        const key = JSON.stringify([city, venue, url, start]);
        const status = value('status');
        const mode = value('mode');
        if (
          (status !== undefined &&
            !/^https?:\/\/schema\.org\/EventScheduled$/.test(String(status))) ||
          (mode !== undefined &&
            !/^https?:\/\/schema\.org\/OfflineEventAttendanceMode$/.test(String(mode))) ||
          unavailable(title)
        ) {
          closed.add(key);
          continue;
        }
        const event = listing(
          {
            title,
            url,
            provider: 'Artsdata',
            start,
            end: value('end'),
            venue: venue + ' · ' + city,
            category: 'Arts & culture',
            ageRange: value('age'),
            price: String(value('free')).toLowerCase() === 'true' ? 0 : null,
          },
          window,
        );
        if (!event) continue;
        const english = binding('name')['xml:lang'] === 'en';
        const old = accepted.get(key);
        if (old && (old.event.price === null || event.price === null))
          old.event.price = event.price = null;
        if (
          !old ||
          (english && !old.english) ||
          (english === old.english && title.length < old.event.title.length)
        )
          accepted.set(key, { event, english });
      }
      const events = [...accepted].filter(([key]) => !closed.has(key)).map(([, row]) => row.event);
      return { events, truncated: rows.length === 2200 };
    },
  };
}

export const ottawaCalendar: Provider = {
  name: '613cal',
  url: 'https://613cal.ca/events.json',
  accept: 'application/json',
  parse(data, window) {
    const response = object(data);
    const rows = entries(response['events']);
    const sent = response['generated_at'];
    const asOf =
      typeof sent === 'string' && /(?:Z|[+-]\d\d:\d\d)$/.test(sent)
        ? Date.parse(localInstant(sent, window.zone) ?? '')
        : NaN;
    if (
      response['schema_version'] !== 1 ||
      rows.length !== response['count'] ||
      !Number.isFinite(asOf) ||
      asOf > window.now + 5 * 60_000 ||
      asOf <= window.now - 48 * 3600_000
    )
      throw new Error('Incomplete or outdated calendar');
    const events: SearchEvent[] = [];
    for (const value of rows) {
      const row = object(value);
      if (
        row['recurrence_kind'] !== 'single' ||
        typeof row['all_day'] !== 'boolean' ||
        (row['status'] != null && row['status'] !== 'scheduled')
      )
        continue;
      const dateOnly = row['all_day'];
      const age = row['age_group'];
      const event = listing(
        {
          title: row['title'],
          url: row['url'],
          provider: '613cal',
          venue: row['venue_name'] ?? row['address'],
          category: row['genre_label'],
          dateOnly,
          start: dateOnly
            ? localInstant(row['starts_at'], window.zone)?.slice(0, 10)
            : row['starts_at'],
          end: row['ends_at'],
          price: row['is_paid'] === false ? 0 : null,
          audience:
            age === 'adults'
              ? 'Adults'
              : age === 'all_ages'
                ? 'All ages'
                : age === 'family_friendly'
                  ? 'Family friendly'
                  : null,
          family: age === 'all_ages' || age === 'family_friendly',
        },
        window,
      );
      if (event) events.push(event);
    }
    return { events, truncated: false, expiresAt: asOf + 48 * 3600_000 };
  },
};

export const domains = [
  'music',
  'arts',
  'community',
  'culture',
  'education',
  'sports',
  'general',
] as const;
export type Domain = (typeof domains)[number];
// Some venues have only public event coordinates. Check these against the Toronto
// region on the device, without ever using or transmitting a household location.
function locality(place: Record<string, unknown>, area: Area) {
  const address = object(place['address']);
  const city = label(address['addressLocality'], 65);
  if (!inRegion(area, city, address['addressRegion'], address['addressCountry'])) return null;
  if (city) return area.cities.includes(city) ? city : null;
  const geo = object(place['geo']);
  const lat = geo['latitude'],
    lon = geo['longitude'];
  if (typeof lat !== 'number' || typeof lon !== 'number') return null;
  return Math.hypot((lat - 43.65) * 111, (lon + 79.38) * 80.4) <= 60 ? area.name : null;
}

export function torontoCalendar(
  area: Area,
  domain: Domain,
  window: CalendarWindow,
  cursor?: string,
): Provider {
  const host = 'https://staging.toronto.togather.foundation';
  const params = new URLSearchParams({
    domain,
    startDate: window.first,
    endDate: addDays(window.first, window.days - 1),
    state: 'published',
    context: 'document',
    limit: '200',
  });
  if (cursor) params.set('after', cursor);
  return {
    name: 'Togather',
    url: host + '/api/v1/events?' + params,
    accept: 'application/json',
    parse(data, window) {
      const rows = entries(object(data)['items']);
      const events: SearchEvent[] = [];
      for (const entry of rows) {
        const row = object(entry);
        if (
          row['@type'] !== 'Event' ||
          row['sel:licenseStatus'] !== 'cc0' ||
          row['license'] !== 'https://creativecommons.org/publicdomain/zero/1.0/' ||
          ![undefined, 'EventScheduled', 'https://schema.org/EventScheduled'].includes(
            row['eventStatus'] as string | undefined,
          ) ||
          ![
            undefined,
            'OfflineEventAttendanceMode',
            'https://schema.org/OfflineEventAttendanceMode',
          ].includes(row['eventAttendanceMode'] as string | undefined)
        )
          continue;
        const place = object(row['location']);
        const city = locality(place, area);
        const name = label(place['name'], 150);
        if (!name || !city) continue;
        const id = publicLink(row['@id']);
        const url = publicLink(row['url']) ?? (id?.startsWith(host + '/events/') ? id : null);
        // The library publishes current capacity and age bands only in its direct data.
        if (!url || new URL(url).hostname === 'tpl.bibliocommons.com') continue;
        const event = listing(
          {
            provider: 'Togather',
            title: row['name'],
            venue: name + ' · ' + city,
            url,
            category: domain,
            ageRange: row['typicalAgeRange'],
            start: row['startDate'],
            end: row['endDate'],
            dateOnly: row['allDay'] === true,
          },
          window,
        );
        if (event) events.push(event);
      }
      const next = object(data)['next_cursor'];
      return {
        events,
        truncated: !!next,
        next: typeof next === 'string' && next.length <= 512 && next.length > 0 ? next : undefined,
      };
    },
  };
}
