// Unit Test: Calgary and Edmonton city feed readers. A parser check with no implemented L2 behaviour of its own, so it carries no trace.
import { calendarWindow } from './calendar-facts';
import { calgaryCalendar, edmontonCalendar } from './city-calendars';

const week = calendarWindow(Date.parse('2026-06-14T07:01:00Z'), 7, 'America/Edmonton');
const venue = 'https://venue.example/skate';
const civic = {
  title: 'Skate outdoors',
  more_info_url: venue,
  event_type: 'Recreation',
  address: 'Plaza',
  all_dates: 'Jun 18 2026 6 - 8 p.m.',
};
const downtown = {
  title: 'Park concert',
  event_venue: 'Central Park',
  begins: '2026-06-15T00:00:00.000',
  ends: '2026-06-15T00:00:00.000',
  start_time: '12:30 PM',
  end_time: '2:30 PM',
  event_link: { url: venue },
};

it('reads only published Calgary sessions with unambiguous local times and a listing', () => {
  const feed = calgaryCalendar;
  const result = feed.parse(
    [
      civic,
      {
        ...civic,
        all_dates:
          'Jun 13 2026 6 - 7 p.m.<br>Jun 15 2026 10:45 a.m. - 1:15 p.m.<br/>Jun 16 2026 09:30 - 11 a.m.<br>Jun 21 2026',
      },
      { ...civic, all_dates: 'Jun 19 2026' },
      ...[
        'Jun 19 2026 10 - 1 p.m.',
        'Mar 39 2026',
        'Jun 16 2026 at sunset',
        'Jun 15 2026 13 p.m.',
        'Jun 14 2026 12 a.m.',
        'Jun 16 2026 <img/>',
      ].map((all_dates) => ({ ...civic, all_dates })),
      { ...civic, title: 'Cancelled' },
      { ...civic, more_info_url: 'http://venue.example' },
      { ...civic, address: undefined },
    ],
    week,
  );
  expect(result.truncated).toBe(false);
  expect(result.events.map((item) => [item.start, item.end])).toEqual([
    ['2026-06-18T18:00:00-06:00', '2026-06-18T20:00:00-06:00'],
    ['2026-06-15T10:45:00-06:00', '2026-06-15T13:15:00-06:00'],
    ['2026-06-16T09:30:00-06:00', '2026-06-16T11:00:00-06:00'],
    ['2026-06-19', null],
  ]);
  expect(result.events[0]).toMatchObject({
    provider: feed.name,
    price: null,
    minutes: null,
    verifiedToday: false,
    venue: 'Plaza · Calgary',
  });
});

it('restricts the Edmonton request to this window and treats a date range as one opening', () => {
  const feed = edmontonCalendar(week);
  expect(new URL(feed.url).searchParams.get('$where')).toBe(
    "begins >= '2026-06-14T00:00:00' AND begins < '2026-06-21T00:00:00'",
  );
  const { events } = feed.parse(
    [
      downtown,
      { ...downtown, ends: '2026-06-18', start_time: '09:13:00' },
      {
        ...downtown,
        start_time: undefined,
        end_time: undefined,
        event_link: { url: 'http://venue.example/' },
      },
      { ...downtown, start_time: '25:30:00' },
      { ...downtown, start_time: '2:30 AM', end_time: '1:20 AM' },
      { ...downtown, ends: '2026-06-14' },
      { ...downtown, begins: '2026-06-16T17:00:00.000' },
      { ...downtown, event_venue: undefined },
    ],
    week,
  );
  expect(events).toHaveLength(3);
  expect(events[0]).toMatchObject({
    provider: feed.name,
    start: '2026-06-15T12:30:00-06:00',
    end: '2026-06-15T14:30:00-06:00',
    url: venue,
    venue: 'Central Park · Edmonton',
  });
  expect(events[1]).toMatchObject({ start: '2026-06-15T09:13:00-06:00', end: null });
  expect(events[2]).toMatchObject({
    start: '2026-06-15',
    end: null,
    url: 'https://www.edmonton.ca/attractions_events/schedule-festivals-events',
  });
});

it('declares cutoffs and rejects malformed or oversized city responses', () => {
  for (const provider of [calgaryCalendar, edmontonCalendar(week)]) {
    expect(provider.parse(Array(2001).fill(null), week).truncated).toBe(true);
    expect(() => provider.parse({ error: true }, week)).toThrow();
    expect(() => provider.parse(Array(2002), week)).toThrow();
  }
});
