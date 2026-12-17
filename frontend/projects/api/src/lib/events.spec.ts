// Acceptance Test
// Traces to: L2-062, L2-281, L2-282, L2-283, L2-285
// Description: An area's events arrive grouped by activity and leave as single occurrences in order of their start.
import { readAreaEvents, readAreas } from './events';

const pottery = {
  title: 'Pottery',
  venue: 'Clay studio',
  url: 'https://example.org/pottery',
  price: 12.5,
  category: 'Arts',
  interests: ['Painting'],
  audience: 'Ages 6–12',
  provider: 'Toronto Public Library',
  minAge: 6,
  maxAge: 12,
  checkedAt: '2026-12-16T06:10:00.1234567-05:00',
  times: [
    ['2026-12-18T13:00:00-05:00', '2026-12-18T15:00:00-05:00', '00112233445566aa'],
    ['2028-03-14T13:00:00-04:00', null, 'A1B2C3D4E5F60718', 88],
  ],
};
const swim = {
  title: 'Leisure Swim',
  venue: 'Pool',
  url: 'https://example.org/swim',
  interests: [],
  minAge: 0,
  maxAge: 120,
  checkedAt: '2026-12-02T06:10:00-05:00',
  times: [['2026-12-19T10:00:00-05:00', '2026-12-19T11:00:00-05:00']],
};
const file = {
  key: 'greater-toronto',
  name: 'Greater Toronto',
  timeZone: 'America/Toronto',
  asOf: '2026-12-16T22:37:05.0303272-05:00',
  count: 3,
  events: [pottery, swim],
};

it('turns each session into one event, soonest first, with unknown facts as null', () => {
  const { events, ...area } = readAreaEvents(file);
  expect(area).toEqual({
    key: 'greater-toronto',
    name: 'Greater Toronto',
    timeZone: 'America/Toronto',
    asOf: file.asOf,
  });
  expect(events.map(({ title, start, end }) => [title, start, end])).toEqual([
    ['Pottery', '2026-12-18T13:00:00-05:00', '2026-12-18T15:00:00-05:00'],
    ['Leisure Swim', '2026-12-19T10:00:00-05:00', '2026-12-19T11:00:00-05:00'],
    ['Pottery', '2028-03-14T13:00:00-04:00', null],
  ]);
  expect(events[1]).toMatchObject({ price: null, category: null, provider: null });
  // The same label as a pick shows for these bounds.
  expect(events.map((event) => event.audience)).toEqual(['Ages 6–12', 'All ages', 'Ages 6–12']);
  expect(events[0]).toMatchObject({ price: 12.5, checkedAt: pottery.checkedAt, minAge: 6 });
  // Any event can be shared, so it has an ID before it has a score.
  expect(events[0].id).toBe('00112233445566aa');
  expect(events[0].score).toBeUndefined();
  expect(events[1].id).toBeUndefined();
  expect(events[2]).toMatchObject({ id: 'A1B2C3D4E5F60718', score: { number: 88 } });
});

it('reads midnight with no end as a date with no time', () => {
  const evening = '2027-01-07T21:00:00-05:00';
  const times = [
    ['2027-01-08T00:00:00-05:00', null],
    ['2027-01-09T00:00:00-05:00', '2027-01-09T02:00:00-05:00'],
    [evening, null],
  ];
  const { events } = readAreaEvents({ ...file, count: 3, events: [{ ...swim, times }] });
  expect(events.map((event) => event.start)).toEqual([
    evening,
    '2027-01-08',
    '2027-01-09T00:00:00-05:00',
  ]);
});

it('keeps what to check before going, and ignores words it does not know', () => {
  const checks = ['opening hours', 'start time', 'the weather', 7, undefined];
  const { events } = readAreaEvents({
    ...file,
    events: checks.map((check) => ({ ...swim, check })),
  });
  expect(events.map((event) => event.check)).toEqual([
    'opening hours',
    'start time',
    undefined,
    undefined,
    undefined,
  ]);
});

it('leaves out an event it cannot use and keeps the rest', () => {
  for (const broken of [
    { title: ' ' },
    { venue: undefined },
    { url: 'javascript:alert(1)' },
    { url: 'http://example.org/swim' },
    { price: -1 },
    { minAge: 13, maxAge: 12 },
    { interests: [4] },
    { checkedAt: 'yesterday' },
    { times: undefined },
    { times: [['2026-12-19', null]] },
    { times: [['2026-02-30T10:00:00-05:00', null]] },
    { times: [['2026-12-19T10:00:00-05:00', '2026-12-19T10:00:00-05:00']] },
  ]) {
    const { events } = readAreaEvents({ ...file, events: [{ ...swim, ...broken }, pottery] });
    expect([broken, events.map((event) => event.title)]).toEqual([broken, ['Pottery', 'Pottery']]);
  }
});

it('refuses an answer that is not a list of events or areas', () => {
  for (const answer of [
    null,
    '<html></html>',
    { ...file, name: '' },
    { ...file, timeZone: 'Mars/Olympus' },
    { ...file, asOf: '2026-12-16' },
    { ...file, events: {} },
  ])
    expect(() => readAreaEvents(answer)).toThrow();
  const area = { key: 'greater-toronto', name: 'Greater Toronto', count: 3 };
  expect(readAreas([area])).toEqual([area]);
  for (const answer of [null, {}, [null], [{ ...area, key: '' }], [{ ...area, name: 7 }]])
    expect(() => readAreas(answer)).toThrow();
});
