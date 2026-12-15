// Unit Test: Ottawa recreation schedule reader. A parser check with no implemented L2 behaviour of its own, so it carries no trace.
import { ottawaRecreation } from './ottawa-recreation';
import { calendarWindow } from './calendar-facts';
import { openPage } from './import-client';

const zone = 'America/Toronto';
const range = calendarWindow(Date.parse('2026-12-14T12:00Z'), 30, zone);
const url = 'https://ottawa.ca/en/recreation-and-parks/facilities/place-listing/test-hall';
const facility = {
  name: 'Test Hall',
  url,
  scrapedAt: '2026-12-14',
  specialHoursHtmlId: 0,
  notificationsHtmlId: 0,
};
const slot = {
  name: 'badminton - family',
  rawActivity: 'Family badminton',
  facilityUrl: url,
  startDate: '2026-11-30',
  endDate: '2026-12-28',
  weekday: 'monday',
  startTime: '09:00',
  endTime: '10:30',
  reservationRequired: true,
  exceptionsHtmlId: 0,
};
const data = {
  activity: [slot],
  facility: [facility],
  error: [],
  html: [{ id: 0, html: '' }],
  attribution: [
    { text: 'Compiled data © Patrick Gaskin. https://github.com/ottrec/scraper' },
    {
      text: 'Facility information and schedules © City of Ottawa. https://ottawa.ca/en/recreation-and-parks/facilities/place-listing',
    },
    { text: 'Address data © Patrick Gaskin.' },
  ],
};

function parse(update: Record<string, unknown>) {
  return ottawaRecreation.parse({ ...data, ...update }, range);
}

it('uses inclusive weekday ranges or a specific local date without claiming travel or price', () => {
  const result = parse({});
  expect(result.expiresAt).toBe(Date.parse('2026-12-16T00:00-05:00'));
  expect(result.events.map((x) => x.start.slice(0, 10))).toEqual([
    '2026-12-14',
    '2026-12-21',
    '2026-12-28',
  ]);
  expect(result.events[0]).toMatchObject({
    provider: 'OttRec',
    venue: 'Test Hall · Ottawa',
    title: 'Family badminton',
    url,
    start: '2026-12-14T09:00:00-05:00',
    end: '2026-12-14T10:30:00-05:00',
    audience: 'Check reservations and age limits',
    minutes: null,
    price: null,
    verifiedToday: false,
  });
  expect(parse({ activity: [{ ...slot, weekday: '2026-12-22' }] }).events).toHaveLength(1);
});

it('stops before a change to special hours or a holiday schedule and fails closed on other notices', () => {
  function change(html: string, where: 'session' | 'site') {
    return parse({
      html: [...data.html, { id: 1, html }],
      ...(where === 'site'
        ? { facility: [{ ...facility, specialHoursHtmlId: 1 }] }
        : { activity: [{ ...slot, exceptionsHtmlId: 1 }] }),
    }).events.map((x) => x.start.slice(0, 10));
  }
  expect(
    change(
      '<ul><li>Thursday, December 24, 7 am to noon</li><li>Friday, January 1, closed</li></ul>',
      'site',
    ),
  ).toEqual(['2026-12-14', '2026-12-21']);
  expect(
    change(
      '<ul><li><strong>Monday, December 21 to Sunday, January 3</strong> <ul><li>See Winter Break schedule.</li></ul></li></ul>',
      'session',
    ),
  ).toEqual(['2026-12-14']);
  for (const value of [
    '<p>Closed until further notice</p>',
    '<ul><li>Monday, December 24, closed</li></ul>',
    '<ul><li>December 31, closed</li></ul><img src="/private">',
    '<ul><li>December 14, closed</li></ul>',
  ]) {
    expect(change(value, 'session')).toEqual([]);
    expect(change(value, 'site')).toEqual([]);
  }
});

it('skips facility warnings and parsing errors and rejects unknown terms, stale or malformed schedules', () => {
  expect(parse({ error: [{ facilityUrl: url }] }).events).toHaveLength(0);
  expect(parse({ facility: [{ ...facility, notificationsHtmlId: 2 }] }).events).toHaveLength(0);
  for (const change of [
    { startDate: null },
    { startDate: '2026-11-31' },
    { endDate: '2026-11-29' },
    { weekday: '2026-12-29' },
    { endTime: '08:59' },
    { startTime: '8' },
    { exceptionsHtmlId: 7 },
    { rawActivity: 'Cancelled' },
    { name: 'members only' },
  ])
    expect(parse({ activity: [{ ...slot, ...change }] }).events).toHaveLength(0);
  for (const update of [
    { facility: [{ ...facility, scrapedAt: '2026-12-12' }] },
    { facility: [{ ...facility, scrapedAt: '2026-12-15' }] },
    { facility: [{ ...facility, url: 'https://other.org/test' }] },
    { attribution: data.attribution.slice(1) },
    { attribution: [...data.attribution, { text: 'Changed terms' }] },
    { facility: [facility, facility] },
    { html: [] },
    { error: [{}] },
    { activity: 'partial' },
  ])
    expect(() => parse(update)).toThrow();
});

it('retains a local parsing fallback for large public feeds on browsers without workers', async () => {
  vi.stubGlobal('Worker', undefined);
  try {
    const text = JSON.stringify(data) + ' '.repeat(140000);
    const response = await openPage(
      { text, range, source: { kind: 'ottRec' } },
      new AbortController().signal,
    );
    expect(response.events).toEqual(parse({}).events);
  } finally {
    vi.unstubAllGlobals();
  }
});
