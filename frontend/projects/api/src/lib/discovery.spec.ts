// Acceptance Test
// Traces to: L2-040, L2-057
// Description: Search reads one bounded discovery window by local start date and drops malformed or non-public links.
import { type DiscoveryWindow, readDiscovery } from './discovery';

const response: DiscoveryWindow = {
  asOf: '2026-10-30T20:00:00.1234567-04:00',
  days: 7,
  timeZone: 'America/Toronto',
  checkedCount: 2,
  travel: 'walk',
  travelLimit: 25,
  events: [
    {
      title: 'Concert',
      venue: 'Main stage',
      url: 'https://tickets.example.org/1',
      start: '2026-11-05T22:00:00-05:00',
      end: '2026-11-06T00:30:00-05:00',
      minutes: 10,
      price: null,
      interests: [],
      provider: null,
      audience: null,
      category: null,
      minAge: 18,
      maxAge: 120,
      verifiedToday: false,
      confidence: 'Early look',
    },
  ],
};

it('bounds the window by local start date across offset changes', () => {
  expect(readDiscovery(response, 7)).toEqual(response);
  for (const update of [
    { end: null, start: '2026-10-29T20:00:00-04:00' },
    { end: null, start: '2026-11-06T00:00:00-05:00' },
    { end: null, start: '2026-10-30T24:00:00-04:00' },
    { end: '2026-11-06T23:00:00-05:00' },
    { start: '2026-11-05T22:00:00' },
    { minAge: 20, maxAge: 19 },
    { minutes: 26 },
  ])
    expect(() =>
      readDiscovery({ ...response, events: [{ ...response.events[0], ...update }] }),
    ).toThrow();
  expect(() => readDiscovery({ ...response, asOf: '2026-02-30T12:00:00Z', events: [] })).toThrow();
});
it('rejects malformed or non-public links before indexing', () => {
  for (const url of [
    'javascript:x',
    'http://unprotected.example',
    'https://user:pass@venue.example',
    'https://127.0.0.1/foo',
    'https://work.local.',
    'https://host.example:9000',
  ]) {
    expect(() =>
      readDiscovery({ ...response, events: [{ ...response.events[0], url }] }),
    ).toThrow();
  }
});
