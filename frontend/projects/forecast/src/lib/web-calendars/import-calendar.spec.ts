// Unit Test: saved calendar file reader. A parser check with no implemented L2 behaviour of its own, so it carries no trace.
import { readFiles } from './import-calendar';

const now = Date.parse('2026-06-08T16:00:00Z');
function file(name: string, text: string, size = text.length) {
  return { name, size, text: async () => text } as File;
}
const load = (input: File, signal = new AbortController().signal) =>
  readFiles({ files: [input], zone: 'America/Toronto', days: 7, now }, signal);
const data = {
  '@type': 'MusicEvent',
  name: 'Concert',
  location: { name: 'Grand Hall' },
  url: 'https://venue.example/concert',
  startDate: '2026-06-12T19:00:00-04:00',
  offers: { price: '10', priceCurrency: 'CAD' },
};
const event = String.raw`BEGIN:VEVENT
UID:show
DTSTART;TZID=America/Toronto:20260612T190000
DTEND:20260613T010000Z
SUMMARY:Summer
  music
LOCATION:Grand Hall\, first floor
URL;VALUE=URI:https://venue.example/concert
BEGIN:VALARM
SUMMARY:Ignore this
END:VALARM
END:VEVENT`;
function cal(...rows: string[]) {
  return file('town.ics', ['BEGIN:VCALENDAR', ...rows, 'END:VCALENDAR'].join('\r\n'));
}
afterEach(() => vi.unstubAllGlobals());

it('reads explicit ages and distinct concurrent events linked from the same programme page', async () => {
  const html =
    'İ<script type="application/ld+json">' +
    JSON.stringify([
      data,
      { ...data, name: 'Lego', typicalAgeRange: '6-12' },
      { ...data, name: 'Film', typicalAgeRange: '18+' },
      { ...data, name: 'Other', typicalAgeRange: '9-5' },
    ]) +
    '</SCRIPT >';
  const result = await load(file('library.html', html));
  expect(result.events).toHaveLength(4);
  expect(result.events.find((item) => item.title === 'Lego')).toMatchObject({
    minAge: 6,
    maxAge: 12,
    audience: 'Ages 6-12',
  });
  expect(result.events.find((item) => item.title === 'Film')).toMatchObject({
    minAge: 18,
    maxAge: 120,
  });
  expect(result.events.find((item) => item.title === 'Other')?.minAge).toBeUndefined();
});

it('reads folded public iCalendar entries, local dates and UTC, never alarms or repeated rules', async () => {
  const result = await load(
    cal(event, event, event.replace('UID:show', 'RRULE:FREQ=WEEKLY').replace('190000', '193000')),
  );
  expect(result.events).toHaveLength(1);
  expect(result.events[0]).toMatchObject({
    title: 'Summer music',
    venue: 'Grand Hall, first floor',
    minutes: null,
    url: data.url,
    start: data.startDate,
    end: '2026-06-12T21:00:00-04:00',
  });
  const allDay = event
    .replace('DTSTART;TZID=America/Toronto:20260612T190000', 'DTSTART;VALUE=DATE:20260612')
    .replace('DTEND:20260613T010000Z', 'DTEND;VALUE=DATE:20260613');
  expect((await load(cal(allDay))).events[0].start).toBe('2026-06-12');
  for (const line of [
    'CLASS:PRIVATE',
    'STATUS:TENTATIVE',
    'STATUS:CANCELLED',
    'EXDATE:20260612T190000Z',
    'RDATE:20260613T190000Z',
  ]) {
    expect((await load(cal(event.replace('UID:show', line)))).events).toHaveLength(0);
  }
  expect(
    (await load(cal(event, event.replace('UID:show', 'UID:show\nSTATUS:CANCELLED')))).events,
  ).toHaveLength(0);
  expect((await load(cal(event.replace('America/Toronto', 'Unknown/Zone')))).events).toHaveLength(
    0,
  );
  expect((await load(cal('METHOD:REQUEST', event))).events).toHaveLength(0);
  expect((await load(cal('METHOD:PUBLISH', event))).events).toHaveLength(1);
  expect(
    (await load(cal(event.replace('UID:show', 'CLASS:PRIVATE\nCLASS:PUBLIC')))).events,
  ).toHaveLength(0);
});

it('matches places by document-local identifiers and declines unclear prices and attendance', async () => {
  const room = {
    '@id': 'https://venue.example/about#room',
    '@type': 'MusicVenue',
    name: 'Town Hall',
  };
  const show = { ...data, location: { '@id': room['@id'] }, isAccessibleForFree: true };
  const graph = async (...nodes: unknown[]) =>
    (await load(file('calendar.jsonld', JSON.stringify({ '@graph': nodes })))).events;
  expect((await graph(show, room))[0]).toMatchObject({ venue: 'Town Hall', price: null });
  expect(await graph(room, show, { ...room, name: 'A different room' })).toHaveLength(0);
  expect(await graph({ ...show, location: [room, room] })).toHaveLength(0);
  expect(
    await graph({ ...show, location: { ...room, '@type': 'https://schema.org/VirtualLocation' } }),
  ).toHaveLength(0);
  expect((await graph({ ...show, offers: [{ price: 0 }, data.offers] }, room))[0].price).toBeNull();
  expect((await graph({ ...show, offers: undefined }, room))[0].price).toBe(0);
});

it('extracts public facts only from saved structured data, without resolving URLs or running HTML', async () => {
  const fetch = vi.fn();
  vi.stubGlobal('fetch', fetch);
  const json = JSON.stringify({
    '@context': 'https://malicious.example',
    '@graph': [
      data,
      {
        ...data,
        eventStatus: 'https://schema.org/EventCancelled',
        name: 'Off',
        url: 'https://example.org/off',
      },
      { ...data, location: { '@type': 'VirtualLocation', name: 'Online' } },
      { ...data, offers: { availability: 'SoldOut' } },
      { ...data, name: '<img src=x onerror=alert(1)>' },
      { ...data, url: 'javascript:alert(1)' },
    ],
  });
  const html =
    '<img src="https://malicious.example/track"><script>throw Error()</script><script type="application/ld+json">broken</script><script type="application/ld+json">' +
    json +
    '</script>';
  for (const input of [file('events.jsonld', json), file('events.html', html)]) {
    const result = await load(input);
    expect(result.events).toHaveLength(1);
    expect(result.events[0]).toMatchObject({
      title: 'Concert',
      venue: 'Grand Hall',
      price: 10,
      minutes: null,
      verifiedToday: false,
    });
  }
  expect(fetch).not.toHaveBeenCalled();
});

it('rejects huge files, unexpected types, cancellation and stale or incomplete listings', async () => {
  await expect(load(file('huge.ics', event, 3_000_000))).rejects.toThrow();
  await expect(load(file('upload.exe', event))).rejects.toThrow();
  await expect(load(file('broken.json', 'no'))).rejects.toThrow();
  await expect(load(cal(event), AbortSignal.abort())).rejects.toThrow();
  const records = [
    { ...data, startDate: '2020-06-12' },
    { ...data, location: null },
    { ...data, url: 'http://127.0.0.1/' },
  ];
  expect((await load(file('events.json', JSON.stringify(records)))).events).toHaveLength(0);
});

it('combines calendars locally, skips broken siblings, drops duplicate sessions and excludes filenames', async () => {
  const show = file('sensitive-location.json', JSON.stringify(data));
  const bad = file('hidden.json', 'broken');
  const read = (files: File[]) =>
    readFiles({ files, zone: 'America/Toronto', days: 7, now }, new AbortController().signal);
  const result = await read([show, cal(event), show, bad]);
  expect(result.events.map((item) => item.title).sort()).toEqual(['Concert', 'Summer music']);
  expect(result.skippedFiles).toBe(1);
  expect(JSON.stringify(result)).not.toMatch(/sensitive-location|hidden/);
  await expect(read(Array(9).fill(show))).rejects.toThrow();
  await expect(read(Array(5).fill(file('big.ics', event, 2_000_000)))).rejects.toThrow();
  await expect(read([])).rejects.toThrow();
});
