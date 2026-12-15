// Unit Test: public feed readers and shared calendar facts. A parser check with no implemented L2 behaviour of its own, so it carries no trace.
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

it('uses the publisher province for ambiguous cities and rejects a conflicting country', () => {
  const source = artsCalendar(areas.find((a) => a.name === 'London & Middlesex')!);
  const locations = (region?: string, country = 'CA') =>
    source.parse(
      {
        results: {
          bindings: [
            {
              ...arts,
              city: { value: 'Melbourne' },
              region: { value: region },
              country: { value: country },
            },
          ],
        },
      },
      range,
    ).events;
  expect(locations('CA-ON')).toHaveLength(1);
  expect(locations('Ontario', 'Canada')).toHaveLength(1);
  expect(locations()).toEqual([]);
  expect(locations('Québec')).toEqual([]);
  expect(locations('ON', 'Australia')).toEqual([]);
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

it('can find family leads without turning an unknown age range into a numeric claim', () => {
  const data = [
    listing({ ...base, title: 'Family workshop' }, range)!,
    listing({ ...base, title: 'Family stories for adults only' }, range)!,
    listing({ ...base, title: 'All ages clay class' }, range)!,
    listing({ ...base, title: 'Programme pour enfants' }, range)!,
  ];
  const index = new EventIndex(data, range.first);
  const find = (query: string) => index.search({ filters: { ...emptyFilters(), query }, now }).ids;
  expect(find('kids')).toEqual([0, 2, 3]);
  expect(find('kids ages 4 and 8')).toEqual([2]);
  expect(data[0].audience).toBe('Check age limits');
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

it('excludes closures and remote or waitlisted sessions even when marked as offline', () => {
  const source = torontoCalendar(toronto, 'music', range);
  const names = [
    'Virtual: Ballet',
    'Meet the author (online)',
    'Online concert',
    'Closed For The Holidays',
    'Happy Holidays (CLOSED)',
    'Webinaire en français',
    'Annulé',
    'Ce concert est à guichets fermés',
    'Registration is now full',
    'Join the wait list',
    'Session is full',
  ];
  const places = ['Online', 'Virtual', 'En ligne', 'Zoom', 'Online event', 'TBD'];
  const items = [
    ...names.map((name) => ({ ...item, name })),
    ...places.map((name) => ({ ...item, location: { ...item.location, name } })),
  ].map((row) => ({ ...row, eventAttendanceMode: 'OfflineEventAttendanceMode' }));
  expect(source.parse({ items }, range).events).toEqual([]);
  const topics = [
    'Virtual Reality Demo',
    'Closed captions',
    'Protect Yourself Online',
    'Online Safety',
  ];
  for (const title of topics)
    expect(listing({ ...base, title, venue: 'Lecture hall or by Zoom' }, range)).toBeDefined();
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
  expect(ottawaCalendar.parse(source, range).expiresAt).toBe(Date.parse('2026-06-10T12:00:00Z'));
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
    { generated_at: '2026-06-08T12:00:00' },
    { generated_at: '2026-06-06T16:00:00Z' },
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
    fetch.mockRejectedValue(new TypeError()).mockResolvedValueOnce(response);
    await expect(
      new CalendarClient().load(other.name, 'music', 7, now, new AbortController().signal),
    ).rejects.toThrow();
  }
  const controller = new AbortController();
  controller.abort();
  await expect(
    new CalendarClient().load(other.name, 'music', 7, now, controller.signal),
  ).rejects.toThrow();
  // Each attempt contacted the three independent Ottawa calendars. Aborting made no request.
  expect(fetch).toHaveBeenCalledTimes(15);
  expect(new Set(fetch.mock.calls.map(([url]) => new URL(url).hostname))).toEqual(
    new Set(['query.artsdata.ca', '613cal.ca', 'data.ottrec.ca']),
  );
});

it('checks every requested discipline before following cursors on the same host and detects cycles', async () => {
  vi.useFakeTimers();
  try {
    const calls: { domain: string; date: number; after: string | null }[] = [];
    const cursor = 'https://bad.example/other?state=draft&extra=true';
    const progress: number[] = [];
    vi.stubGlobal(
      'fetch',
      vi.fn(async (value: string) => {
        const url = new URL(value);
        if (url.hostname === 'query.artsdata.ca')
          return Response.json({ results: { bindings: [arts] } });
        expect(url.origin + url.pathname).toBe(
          'https://staging.toronto.togather.foundation/api/v1/events',
        );
        const domain = url.searchParams.get('domain') ?? '';
        const after = url.searchParams.get('after');
        calls.push({ domain, date: Date.now(), after });
        return Response.json({
          items: [{ ...item, name: domain + (after ? ' late' : '') }],
          next_cursor: domain === 'music' ? cursor : null,
        });
      }),
    );
    const pending = new CalendarClient().load(
      toronto.name,
      'all',
      7,
      now,
      new AbortController().signal,
      (scan) => {
        expect(scan.result.limited).toContain('Calendar search');
        progress.push(scan.result.events.length);
      },
    );
    await vi.advanceTimersByTimeAsync(90000);
    const result = await pending;
    expect(calls.map((c) => c.domain)).toEqual([
      'music',
      'arts',
      'community',
      'culture',
      'education',
      'sports',
      'general',
      'music',
    ]);
    for (let i = 1; i < calls.length; i++)
      expect(calls[i].date - calls[i - 1].date).toBeGreaterThanOrEqual(10_000);
    expect(calls.at(-1)?.after).toBe(cursor);
    expect(result.limited).toEqual(['Togather']);
    expect(result.more).toBeUndefined();
    expect(result.events).toHaveLength(9);
    expect(progress.at(-1)).toBe(9);
  } finally {
    vi.useRealTimers();
  }
});

it('continues a broad scan one page at a time without refetching providers or duplicating listings', async () => {
  vi.useFakeTimers();
  try {
    const calls: string[] = [];
    const cursor = 'https://bad.example/foo?a=1&state=draft';
    vi.stubGlobal(
      'fetch',
      vi.fn(async (url: string) => {
        const { origin, searchParams } = new URL(url);
        if (origin === 'https://query.artsdata.ca') {
          calls.push('artsdata');
          return Response.json({ results: { bindings: [arts] } });
        }
        expect(origin).toBe('https://staging.toronto.togather.foundation');
        expect(searchParams.get('state')).toBe('published');
        const topic = searchParams.get('domain')!;
        const after = searchParams.get('after');
        calls.push(topic + (after ? ' next' : ''));
        if (after) expect(after).toBe(cursor);
        return Response.json({
          items: [
            { ...item, name: topic },
            ...(after ? [{ ...item, name: topic + ' encore' }] : []),
          ],
          next_cursor:
            !after && ['music', 'arts', 'community', 'culture', 'education'].includes(topic)
              ? cursor
              : null,
        });
      }),
    );
    const client = new CalendarClient();
    const start = Date.now();
    const initial = new AbortController();
    const pending = client.load(toronto.name, 'all', 7, now, initial.signal);
    await vi.advanceTimersByTimeAsync(90_000);
    const first = await pending;
    initial.abort(); // The calendar picker closes once results appear.
    expect(first.more?.available(start + 20 * 60_000 - 1)).toBe(true);
    expect(first.more?.available(start + 20 * 60_000)).toBe(false);
    expect(first.events).toHaveLength(11);
    expect(first.limited).toEqual(['Togather']);
    expect(calls).toHaveLength(11);
    const parent = new AbortController();
    const canceled = first.more!.load(parent.signal);
    parent.abort();
    await expect(canceled).rejects.toMatchObject({ name: 'AbortError' });
    const signal = new AbortController().signal;
    const next = first.more!.load(signal);
    await expect(first.more!.load(signal)).rejects.toThrow();
    await vi.advanceTimersByTimeAsync(9_999);
    expect(calls).toHaveLength(11);
    await vi.advanceTimersByTimeAsync(1);
    const second = await next;
    expect(second.events).toHaveLength(12);
    expect(first.events).toHaveLength(11);
    await expect(first.more!.load(signal)).rejects.toThrow();
    await vi.advanceTimersByTimeAsync(11_000);
    expect(calls).toHaveLength(12);
    const last = await second.more!.load(signal);
    expect(last.events).toHaveLength(13);
    expect(last.limited).toEqual([]);
    expect(last.more).toBeUndefined();
    expect(calls.slice(-2)).toEqual(['culture next', 'education next']);
    expect(calls.filter((c) => c === 'artsdata')).toHaveLength(1);
  } finally {
    vi.useRealTimers();
  }
});

it('respects publisher backoff on later pages and retries only the outstanding cursor', async () => {
  vi.useFakeTimers();
  try {
    const fetch = vi
      .fn()
      .mockResolvedValueOnce(Response.json({ results: { bindings: [] } }))
      .mockResolvedValueOnce(Response.json({ items: [item], next_cursor: 'resume' }))
      .mockResolvedValueOnce(new Response(null, { status: 429, headers: { 'Retry-After': '420' } }))
      .mockResolvedValueOnce(Response.json({ items: [{ ...item, name: 'Late show' }] }));
    vi.stubGlobal('fetch', fetch);
    const signal = new AbortController().signal;
    const initial = await new CalendarClient().load(toronto.name, 'music', 7, now, signal);
    const more = initial.more!;
    await vi.advanceTimersByTimeAsync(10_000);
    await expect(more.load(signal)).rejects.toThrow();
    expect(initial.events).toHaveLength(1);
    await vi.advanceTimersByTimeAsync(419_999);
    expect(more.available(Date.now())).toBe(false);
    await expect(more.load(signal)).rejects.toThrow();
    expect(fetch).toHaveBeenCalledTimes(3);
    await vi.advanceTimersByTimeAsync(1);
    expect(more.available(Date.now())).toBe(true);
    const result = await more.load(signal);
    expect(result.events).toHaveLength(2);
    expect(result.more).toBeUndefined();
    expect(fetch.mock.calls[2][0]).toBe(fetch.mock.calls[3][0]);
    expect(new URL(fetch.mock.calls[3][0]).searchParams.get('after')).toBe('resume');
  } finally {
    vi.useRealTimers();
  }
});

it('stops at the shared page limit and refuses expired continuations without a request', async () => {
  vi.useFakeTimers();
  try {
    let requests = 0;
    vi.stubGlobal(
      'fetch',
      vi.fn(async (url: string) =>
        Response.json(
          url.includes('artsdata.ca')
            ? { results: { bindings: [] } }
            : { items: [item], next_cursor: String(++requests) },
        ),
      ),
    );
    const signal = new AbortController().signal;
    let result = await new CalendarClient().load(toronto.name, 'music', 7, now, signal);
    for (let i = 1; i < 30; i++) {
      await vi.advanceTimersByTimeAsync(10_000);
      result = await result.more!.load(signal);
    }
    expect(requests).toBe(30);
    expect(result.more).toBeUndefined();
    expect(result.limited).toEqual(['Togather']);
    const first = await new CalendarClient().load(toronto.name, 'music', 7, now, signal);
    await vi.advanceTimersByTimeAsync(20 * 60_000);
    await expect(first.more!.load(signal)).rejects.toThrow();
    expect(requests).toBe(31);
  } finally {
    vi.useRealTimers();
  }
});

it('cancels the remaining categories as soon as a user opens early results', async () => {
  const controller = new AbortController();
  const request = vi.fn(async (url: string) =>
    Response.json(
      url.includes('artsdata.ca') ? { results: { bindings: [arts] } } : { items: [item] },
    ),
  );
  vi.stubGlobal('fetch', request);
  const pending = new CalendarClient().load(toronto.name, 'all', 7, now, controller.signal, () =>
    controller.abort(),
  );
  await expect(pending).rejects.toMatchObject({ name: 'AbortError' });
  expect(request).toHaveBeenCalledTimes(2);
});

it('combines a municipal calendar with the regional scan and keeps the authoritative session', async () => {
  const city = {
    version: 1,
    asOf: new Date(now - 3600_000).toISOString(),
    count: 2,
    events: [
      {
        details: {
          title: 'Art class',
          provider: 'Toronto Public Library',
          url: 'https://tpl.bibliocommons.com/events/1',
          venue: 'Grand Hall',
          minAge: 6,
          maxAge: 12,
          audience: 'Ages 6–12',
          price: null,
        },
        times: [
          ['2026-06-11T17:00:00-04:00', '2026-06-11T19:00:00-04:00'],
          ['2026-06-12T17:00:00-04:00', '2026-06-12T19:00:00-04:00'],
        ],
      },
    ],
  };
  vi.useFakeTimers();
  vi.setSystemTime(now);
  try {
    const request = vi.fn(async (url: string | URL, init: RequestInit) => {
      const target = new URL(url);
      if (target.hostname === 'query.artsdata.ca')
        return Response.json({ results: { bindings: [arts] } });
      if (target.hostname === 'staging.toronto.togather.foundation')
        return Response.json({ items: [item] });
      expect(target.origin).toBe(location.origin);
      expect(target.pathname).toBe('/toronto-v1.json');
      expect(init).toMatchObject({
        credentials: 'omit',
        referrerPolicy: 'no-referrer',
        mode: 'same-origin',
        cache: 'no-cache',
      });
      return Response.json(city);
    });
    vi.stubGlobal('fetch', request);
    const scans: number[] = [];
    const pending = new CalendarClient().load(
      toronto.name,
      'all',
      7,
      now,
      new AbortController().signal,
      (scan) => scans.push(scan.pages),
      { bundled: true, keys: ['city'] },
    );
    await vi.advanceTimersByTimeAsync(80000);
    const result = await pending;
    expect(result.failed).toEqual([]);
    expect(result.limited).toEqual([]);
    expect(result.expiresAt).toBe(now + 47 * 3600_000);
    expect(result.events.map((e) => e.provider)).toEqual([
      'Togather',
      'Toronto Public Library',
      'Toronto Public Library',
    ]);
    expect(result.events[1]).toMatchObject({ minAge: 6, maxAge: 12, price: null });
    expect(scans).toEqual([1, 2, 3, 4, 5, 6, 7, 8, 9]);
    expect(request).toHaveBeenCalledTimes(9);
  } finally {
    vi.useRealTimers();
  }
});

it('keeps working regional calendars when the shared city file is absent', async () => {
  vi.stubGlobal('fetch', async (url: string | URL) =>
    new URL(url).hostname === 'query.artsdata.ca'
      ? Response.json({ results: { bindings: [arts] } })
      : new Response(null, { status: 503 }),
  );
  const result = await new CalendarClient().load(
    toronto.name,
    'all',
    7,
    now,
    new AbortController().signal,
    undefined,
    { bundled: false, keys: ['city'] },
  );
  expect(result.events).toHaveLength(1);
  expect(result.failed).toEqual(
    expect.arrayContaining(['Toronto recreation and library', 'Togather']),
  );
  expect(result.sources).toEqual(['Artsdata']);
});

it('honours a publisher backoff and keeps the other healthy calendar available', async () => {
  const request = vi.fn(async (url: string) =>
    url.includes('artsdata.ca')
      ? Response.json({ results: { bindings: [arts] } })
      : new Response(null, { status: 429, headers: { 'Retry-After': '600' } }),
  );
  vi.stubGlobal('fetch', request);
  const client = new CalendarClient();
  for (const query of ['all', 'arts']) {
    const result = await client.load(toronto.name, query, 7, now, new AbortController().signal);
    expect(result.failed).toEqual(['Togather']);
    expect(result.events).toHaveLength(1);
  }
  expect(request).toHaveBeenCalledTimes(2);
});

it('retains venues in range with coordinates but no city and rejects contradictory addresses', () => {
  const read = (geo: unknown, city?: string) =>
    torontoCalendar(toronto, 'arts', range).parse(
      {
        items: [{ ...item, location: { name: 'Stage', geo, address: { addressLocality: city } } }],
      },
      range,
    ).events;
  const location = { latitude: 43.55, longitude: -79.58 };
  expect(read(location)[0].venue).toBe('Stage · Greater Toronto');
  expect(read(location, 'Another City')).toHaveLength(0);
  expect(read({ latitude: 45.4, longitude: -75.7 })).toHaveLength(0);
});
