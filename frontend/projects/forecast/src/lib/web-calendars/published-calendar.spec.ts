// Unit Test: published city and library calendar reader. A parser check with no implemented L2 behaviour of its own, so it carries no trace.
import { readPublished } from './published-calendar';

const now = Date.parse('2026-07-11T12:00:00Z');
const details = {
  title: 'Family Time',
  provider: 'Toronto Public Library',
  category: 'Books',
  url: 'https://tpl.bibliocommons.com/events/11',
  venue: 'Central Library',
  audience: 'Ages 0–5',
  minAge: 0,
  maxAge: 5,
  price: 0,
};
const times = [
  ['2026-07-11T07:00:00-04:00', '2026-07-11T08:00:00-04:00'],
  ['2026-07-11T09:00:00-04:00', '2026-07-11T10:00:00-04:00'],
  ['2026-07-20T09:00:00-04:00', '2026-07-20T10:00:00-04:00'],
];
const data = {
  version: 1,
  asOf: '2026-07-10T20:15:12.1234567+00:00',
  count: times.length,
  events: [{ details, times }],
};
const open = (changes: object = {}, days: 7 | 30 = 7) =>
  readPublished({ published: JSON.stringify({ ...data, ...changes }), now, days });

it('expands only upcoming sessions inside the calendar window without a travel or verification claim', () => {
  expect(open().events).toEqual([
    {
      ...details,
      start: times[1][0],
      end: times[1][1],
      interests: [],
      minutes: null,
      verifiedToday: false,
    },
  ]);
  expect(open({}, 30).events).toHaveLength(2);
  expect(open().expiresAt).toBe(Date.parse('2026-07-12T20:15:12.123Z'));
});

it('rejects outdated, incomplete and malformed city files including foreign links', () => {
  for (const update of [
    { version: 0 },
    { count: 2 },
    { count: 48001 },
    { asOf: '2026-07-09T12:00:00Z' },
    { asOf: '2026-07-12T20:00:00Z' },
    { asOf: '2026-07-10' },
    { events: [{ details, times: [times[0], null, times[2]] }] },
    ...[
      { url: 'https://www.toronto.ca/a' },
      { url: 'javascript:x' },
      { price: -1 },
      { minAge: 9 },
      { provider: 'Other' },
    ].map((change) => ({
      events: [{ details: { ...details, ...change }, times }],
    })),
  ])
    expect(() => open(update)).toThrow();
});

it('accepts only the selected library, its own public event path and its feed limit', () => {
  const base = {
    ...details,
    provider: 'Brampton Library',
    url: 'https://bramlib.libnet.info/event/123',
  };
  const check = (change: object = {}, count = 3) =>
    readPublished({
      key: 'brampton',
      now,
      days: 30,
      published: JSON.stringify({
        ...data,
        count,
        events: [{ details: { ...base, ...change }, times }],
      }),
    });
  const events = check();
  expect(events.area).toBe('Brampton Library');
  expect(events.sources).toEqual(['Brampton Library']);
  expect(events.events).toHaveLength(2);
  expect(() => check({}, 501)).toThrow();
  for (const change of [
    { provider: 'Toronto Public Library' },
    { url: 'https://attend.opl.on.ca/event/123' },
    { url: 'https://bramlib.libnet.info/event/123?query=hidden' },
    { url: 'https://bramlib.libnet.info/event/123#details' },
    { url: 'https://bramlib.libnet.info/event/extra' },
    { url: 'https://bramlib.libnet.info/other' },
  ])
    expect(() => check(change)).toThrow();
});
