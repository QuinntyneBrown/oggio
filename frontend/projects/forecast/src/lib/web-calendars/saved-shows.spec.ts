// Unit Test: saved show directory reader. A parser check with no implemented L2 behaviour of its own, so it carries no trace.
import { readFiles } from './import-calendar';

const now = Date.parse('2026-06-10T14:30:00Z');
const show = {
  id: 'summer',
  title: 'Summer show',
  startsAt: '2026-06-11T00:00:00Z',
  startTimeKnown: true,
  status: 'scheduled',
  ageRestriction: '19+',
  venue: { name: 'The Theatre' },
  url: 'https://toronto.hasthings.com/events/summer',
  ticketUrl: 'https://www.ticketmaster.ca/show-mississauga-ontario-06-10-2026/event/123',
  tags: [
    { kind: 'genre', label: 'Jazz' },
    { kind: 'provider', label: 'Booking agent' },
  ],
};
const standard = {
  city: { countryCode: 'CA', url: 'https://toronto.hasthings.com', timezone: 'America/Toronto' },
  generatedAt: '2026-06-10T13:00:00Z',
  license: {
    name: 'ODbL 1.0',
    url: 'https://opendatacommons.org/licenses/odbl/1-0/',
    attribution: 'Data: Has Things (hasthings.com)',
  },
  weather: { forecast: 'ignored' },
  truncated: false,
  windowDays: 7,
};
function load(items: unknown[], changes: object = {}, days: 7 | 30 = 7) {
  const body = JSON.stringify({ ...standard, items, count: items.length, ...changes });
  const file = { name: 'shows.json', size: body.length, text: async () => body } as File;
  return readFiles(
    { files: [file], zone: 'America/Toronto', days, now },
    new AbortController().signal,
  );
}

it('reads a saved directory locally and keeps the published age, genre, city and actual start', async () => {
  const fetch = vi.spyOn(globalThis, 'fetch');
  try {
    const result = await load([show, show]);
    expect(result.limited).toEqual([]);
    expect(result.expiresAt).toBe(Date.parse(standard.generatedAt) + 48 * 3600_000);
    expect(result.events).toHaveLength(1);
    expect(result.events[0]).toMatchObject({
      provider: 'Has Things',
      start: '2026-06-10T20:00:00-04:00',
      end: null,
      venue: 'The Theatre · Mississauga',
      minAge: 19,
      maxAge: 120,
      url: show.url,
      price: null,
      interests: ['Jazz'],
      verifiedToday: false,
    });
    expect(JSON.stringify(result)).not.toMatch(/ticketmaster|weather|Booking agent|shows\.json/);
    expect(fetch).not.toHaveBeenCalled();
  } finally {
    fetch.mockRestore();
  }
});

it('keeps untimed dates separate from a placeholder clock, warns about a partial file and skips unavailable listings', async () => {
  const untimed = {
    ...show,
    id: 'ok',
    url: show.url + '-%D8%A8',
    ticketUrl: null,
    startTimeKnown: false,
    ageRestriction: 'All ages',
  };
  const result = await load(
    [
      untimed,
      show,
      { ...show, status: 'cancelled' },
      { ...show, id: 'booked', status: 'sold-out' },
      { ...show, id: 'next', status: 'postponed' },
      { ...show, id: 'fake', url: 'https://www.example.org/events/test' },
      { ...show, id: 'bad', url: show.url + '?next=example.org' },
    ],
    { truncated: true },
  );
  expect(result.limited).toEqual(['Has Things']);
  expect(result.events).toHaveLength(1);
  expect(result.events[0]).toMatchObject({
    start: '2026-06-10',
    end: null,
    minAge: 0,
    maxAge: 120,
    venue: 'The Theatre',
  });
  expect((await load([show], {}, 30)).limited).toEqual(['Has Things']);
});

it('rejects broken, expired, misattributed and out-of-zone directory files', async () => {
  for (const changes of [
    { license: {} },
    { count: 0 },
    { city: { ...standard.city, timezone: 'America/Halifax' } },
    { generatedAt: '2026-06-08T14:30:00Z' },
    { generatedAt: '2026-06-10T15:00:00Z' },
    { windowDays: 0 },
    { truncated: 'false' },
  ])
    await expect(load([show], changes)).rejects.toThrow();
});
