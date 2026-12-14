import { areas } from './areas';
import { calendarWindow, listing, localInstant, publicLink } from './calendar-facts';
import { artsCalendar, ottawaCalendar, torontoCalendar } from './public-feeds';
import { EventIndex } from '../search/event-index';
import { emptyFilters } from '../search/intent';
import { CalendarClient } from './calendar-client';

const now = Date.parse('2026-06-08T16:00:00Z');
const zone = 'America/Toronto';
const range = calendarWindow(now, 7, zone);
const origin = 'https://venue.example/events/open-house';
const base = {
  title: 'Open House',
  venue: 'Grand Hall',
  start: '2026-06-11T17:00:00',
  url: origin,
  provider: 'Local',
};
const arts = {
  name: { value: 'Art class', 'xml:lang': 'en' },
  url: { value: origin },
  venue: { value: 'Grand Hall' },
  city: { value: 'Toronto' },
  start: { value: '2026-06-11T17:00:00-04:00' },
  status: { value: 'http://schema.org/EventScheduled' },
  free: { value: 'true' },
};
const item = {
  '@type': 'Event',
  'sel:licenseStatus': 'cc0',
  license: 'https://creativecommons.org/publicdomain/zero/1.0/',
  url: origin,
  startDate: '2026-06-11',
  allDay: true,
  name: 'Open House',
  location: { name: 'Grand Hall', address: { addressLocality: 'Toronto' } },
};
const toronto = areas.find((area) => area.extra === 'toronto')!;
const other = areas.find((area) => area.extra === 'ottawa')!;
afterEach(() => vi.unstubAllGlobals());

it('resolves instants and unambiguous wall times in the calendar zone including half hours and DST', () => {
  expect(localInstant('2026-06-11T23:37:19.001Z', zone)).toBe('2026-06-11T19:37:19-04:00');
  expect(localInstant('2026-06-11T23:37:19.001Z', 'America/St_Johns')).toBe(
    '2026-06-11T21:07:19-02:30',
  );
  expect(localInstant('2026-06-11T11:30', zone)).toBe('2026-06-11T11:30:00-04:00');
  expect(localInstant('2026-03-08T02:30:00', zone)).toBeNull();
  expect(localInstant('2026-11-01T01:30:00', zone)).toBeNull();
  expect(localInstant('2026-11-01T01:30:00-04:00', zone)).toBe('2026-11-01T01:30:00-04:00');
  expect(localInstant('2026-02-29T11:30', zone)).toBeNull();
  for (const area of areas) expect(calendarWindow(now, 7, area.zone).first).toBe('2026-06-08');
});

it('rejects insecure links, unpublished times, past or out-of-window records and bad ends', () => {
  for (const text of [
    'https://localhost/x',
    'http://venue.example/x',
    '//example.org/',
    'https://user@example.org',
    'https://127.0.0.1/',
    'https://abc.local/',
    'javascript:alert(1)',
    'https://x.example:4444',
  ]) {
    expect(publicLink(text)).toBeNull();
  }
  for (const changes of [
    { title: 'Cancelled — Concert' },
    { venue: '<img src=foo>' },
    { start: '2026-06-08T11:59:59' },
    { start: '2026-06-15T05:00:00' },
    { start: '2026-06-10' },
    { end: '2026-06-10T17:00:00' },
    { end: '2026-06-13T11:00:00' },
    { end: 'unknown' },
    { title: 'A'.repeat(241) },
  ])
    expect(listing({ ...base, ...changes }, range)).toBeUndefined();
  expect(listing({ ...base, title: 'Crafts &amp; Games' }, range)).toMatchObject({
    title: 'Crafts & Games',
    minutes: null,
    end: null,
    price: null,
    verifiedToday: false,
  });
});

it('keeps one translation, suppresses cancellations and limits the source to the chosen localities', () => {
  const source = artsCalendar(toronto);
  const french = { ...arts, name: { value: 'Atelier', 'xml:lang': 'fr' } };
  const read = (...bindings: unknown[]) => source.parse({ results: { bindings } }, range).events;
  const events = read(
    french,
    arts,
    { ...arts, city: { value: 'Other city' } },
    { ...arts, start: { value: '2026-06-13T17:00:00-04:00' } },
  );
  expect(events).toHaveLength(2);
  expect(events[0]).toMatchObject({ title: 'Art class', price: 0, provider: 'Artsdata' });
  expect(
    read(arts, { ...french, status: { value: 'http://schema.org/EventCancelled' } }),
  ).toHaveLength(0);
  expect(
    read({ ...arts, mode: { value: 'https://schema.org/OnlineEventAttendanceMode' } }),
  ).toHaveLength(0);
  expect(() => source.parse({}, range)).toThrow();
});

it('requires CC0 and keeps date-only listings separate from timed searches', () => {
  const source = torontoCalendar(toronto, 'music', range);
  const response = source.parse(
    {
      items: [
        item,
        { ...item, license: 'other' },
        { ...item, 'sel:licenseStatus': 'pending' },
        { ...item, '@type': 'Organization' },
        { ...item, url: 'https://tpl.bibliocommons.com/events/1' },
        { ...item, location: {} },
        { ...item, eventStatus: 'EventCancelled' },
      ],
      next_cursor: 'another',
    },
    range,
  );
  expect(response.truncated).toBe(true);
  expect(response.events).toHaveLength(1);
  const index = new EventIndex(response.events, range.first);
  const results = (query: string) =>
    index.search({ filters: { ...emptyFilters(), query }, now }).ids;
  expect(results('thursday')).toEqual([0]);
  expect(results('morning')).toEqual([]);
  expect(results('before 6 pm')).toEqual([]);
  expect(results('within 25 min')).toEqual([]);
  expect(results('free')).toEqual([]);
});

it('requires a fresh complete 613cal response and never infers free from a missing price', () => {
  const row = {
    title: 'Art class',
    url: origin,
    starts_at: '2026-06-11T22:30:00Z',
    all_day: false,
    age_group: 'all_ages',
    venue_name: 'Hall',
    recurrence_kind: 'single',
  };
  const source = {
    schema_version: 1,
    generated_at: '2026-06-08T12:00:00Z',
    count: 3,
    events: [row, { ...row, recurrence_kind: 'series' }, { ...row, all_day: true, is_paid: false }],
  };
  const results = ottawaCalendar.parse(source, range).events;
  expect(results).toHaveLength(2);
  expect(results[0]).toMatchObject({
    price: null,
    provider: '613cal',
    minutes: null,
    start: '2026-06-11T18:30:00-04:00',
  });
  expect(results[1]).toMatchObject({ start: '2026-06-11', price: 0 });
  for (const broken of [
    { count: 0 },
    { schema_version: 2 },
    { generated_at: null },
    { generated_at: '2026-06-05T12:00:00Z' },
  ]) {
    expect(() => ottawaCalendar.parse({ ...source, ...broken }, range)).toThrow();
  }
});

it('only requests selected public endpoints, keeps healthy results and caches within the tab', async () => {
  const fetch = vi
    .fn()
    .mockResolvedValueOnce(Response.json({ results: { bindings: [arts] } }))
    .mockResolvedValueOnce(Response.json({ items: [item] }));
  vi.stubGlobal('fetch', fetch);
  const client = new CalendarClient();
  const run = (area = toronto.name) =>
    client.load(area, 'music', 7, now, new AbortController().signal);
  await expect(run('Toronto&host=example.org')).rejects.toThrow();
  expect(fetch).not.toHaveBeenCalled();
  const result = await run();
  expect(result.sources).toEqual(['Artsdata', 'Togather']);
  expect(result.events).toHaveLength(2);
  expect((await run()).events).toHaveLength(2);
  expect(fetch).toHaveBeenCalledTimes(2);
  for (const [url, options] of fetch.mock.calls) {
    expect(['query.artsdata.ca', 'staging.toronto.togather.foundation']).toContain(
      new URL(url).host,
    );
    expect(options).toMatchObject({
      credentials: 'omit',
      mode: 'cors',
      referrerPolicy: 'no-referrer',
      redirect: 'error',
      cache: 'no-store',
    });
  }
  fetch
    .mockResolvedValueOnce(new Response('unavailable', { status: 503 }))
    .mockResolvedValueOnce(Response.json({ items: [item] }));
  const partial = await new CalendarClient().load(
    toronto.name,
    'arts',
    7,
    now,
    new AbortController().signal,
  );
  expect(partial.failed).toEqual(['Artsdata']);
  expect(partial.events).toHaveLength(1);
});

it('rejects oversized declarations and streamed responses, unusable media and noindex', async () => {
  const fetch = vi.fn();
  vi.stubGlobal('fetch', fetch);
  for (const response of [
    Response.json({ results: { bindings: [] } }, { headers: { 'content-length': '5000000' } }),
    Response.json({ results: { bindings: [] } }, { headers: { 'x-robots-tag': 'noindex' } }),
    new Response('<html>error</html>'),
    new Response(' '.repeat(4200000), { headers: { 'content-type': 'application/json' } }),
    new Response('{"broken"', { headers: { 'content-type': 'application/json' } }),
  ]) {
    fetch.mockResolvedValueOnce(response).mockRejectedValueOnce(new TypeError());
    await expect(
      new CalendarClient().load(other.name, 'music', 7, now, new AbortController().signal),
    ).rejects.toThrow();
  }
  const controller = new AbortController();
  controller.abort();
  await expect(
    new CalendarClient().load(other.name, 'music', 7, now, controller.signal),
  ).rejects.toThrow();
  expect(fetch).toHaveBeenCalledTimes(10);
});
