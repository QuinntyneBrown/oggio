import { addDays } from '../search/intent';
import type { SearchEvent } from '../search/event-index';
import { label, listing, object, publicLink, type CalendarWindow } from './calendar-facts';
import type { Provider } from './public-feeds';

// Public Socrata views, requested directly without a token. The extra row
// distinguishes a full result set from one that hit the local row budget.
const limit = 2000;
function rows(data: unknown): unknown[] {
  if (!Array.isArray(data) || data.length > limit + 1) throw new Error('Invalid city calendar');
  return data;
}

function clock(value: unknown) {
  if (typeof value !== 'string' || value.length > 24) return null;
  const time = value.trim().toLowerCase().replaceAll('.', '');
  if (/^(?:[01]\d|2[0-3]):[0-5]\d(?::[0-5]\d)?$/.test(time)) return time;
  const parts = /^(0?[1-9]|1[0-2])(?::([0-5]\d))?\s*(am|pm)$/.exec(time);
  if (!parts) return null;
  const hour = (Number(parts[1]) % 12) + (parts[3] === 'pm' ? 12 : 0);
  return String(hour).padStart(2, '0') + ':' + (parts[2] ?? '00');
}

const months = 'jan feb mar apr may jun jul aug sep oct nov dec'.split(' ');
function calgaryDate(raw: string) {
  // The city lists individual sessions in English, separated by literal <br>s.
  // A trailing meridiem applies to both hours in ranges such as "6 - 8 p.m.".
  const date = /^([a-z]{3}) (\d{1,2}) (\d{4})(?: (.+))?$/.exec(
    raw.trim().toLowerCase().replace(/\s+/g, ' '),
  );
  if (!date) return;
  const month = months.indexOf(date[1]) + 1;
  if (!month) return;
  const day = date[3] + '-' + String(month).padStart(2, '0') + '-' + date[2].padStart(2, '0');
  if (!date[4]) return { start: day, dateOnly: true };
  const times = date[4].split(/\s*[-–]\s*/);
  if (times.length > 2) return;
  const end = clock(times[1]);
  if (times.length === 2 && !end) return;
  const suffix = times[1]?.match(/[ap]\.?m\.?$/)?.[0];
  const start =
    suffix && !/[ap]\.?m\.?$/.test(times[0]) ? clock(times[0] + ' ' + suffix) : clock(times[0]);
  if (!start) return;
  return { start: day + 'T' + start, end: end ? day + 'T' + end : null };
}

export const calgaryCalendar: Provider = {
  name: 'City of Calgary',
  url:
    'https://data.calgary.ca/resource/n625-9k5x.json?' +
    new URLSearchParams({
      $select: 'title,address,event_type,more_info_url,all_dates',
      $limit: String(limit + 1),
    }),
  accept: 'application/json',
  parse(data, window) {
    const items = rows(data);
    const events: SearchEvent[] = [];
    for (const value of items.slice(0, limit)) {
      const row = object(value);
      const venue = label(row['address'], 160);
      const dates = row['all_dates'];
      if (!venue || typeof dates !== 'string' || dates.length > 4096) continue;
      for (const raw of dates.split(/<br\s*\/?>/i)) {
        const date = calgaryDate(raw);
        if (!date) continue;
        const event = listing(
          {
            provider: 'City of Calgary',
            title: row['title'],
            url: row['more_info_url'],
            venue: venue + ' · Calgary',
            category: row['event_type'],
            ...date,
          },
          window,
        );
        if (event) events.push(event);
      }
    }
    return { events, truncated: items.length > limit };
  },
};

const cityCalendar = 'https://www.edmonton.ca/attractions_events/schedule-festivals-events';
function cityDay(value: unknown) {
  return typeof value === 'string'
    ? /^(\d{4}-\d{2}-\d{2})(?:T00:00:00(?:\.0+)?)?$/.exec(value)?.[1]
    : undefined;
}

export function edmontonCalendar(range: CalendarWindow): Provider {
  const until = addDays(range.first, range.days);
  const params = new URLSearchParams({
    $select: 'title,begins,ends,start_time,end_time,event_type,event_link,event_venue',
    $where: "begins >= '" + range.first + "T00:00:00' AND begins < '" + until + "T00:00:00'",
    $order: 'begins',
    $limit: String(limit + 1),
  });
  return {
    name: 'City of Edmonton',
    url: 'https://data.edmonton.ca/resource/64u3-c7bh.json?' + params,
    accept: 'application/json',
    parse(data, window) {
      const items = rows(data);
      const events: SearchEvent[] = [];
      for (const value of items.slice(0, limit)) {
        const row = object(value);
        const venue = label(row['event_venue'], 160);
        const day = cityDay(row['begins']);
        const last = cityDay(row['ends']);
        const start = clock(row['start_time']);
        const end = clock(row['end_time']);
        if (
          !day ||
          !venue ||
          (row['ends'] && (!last || last < day)) ||
          (row['start_time'] && !start) ||
          (row['end_time'] && !end)
        )
          continue;
        // A date span does not prove daily recurrence. Use only the stated
        // opening and never pair the last day's closing time with the first.
        const event = listing(
          {
            provider: 'City of Edmonton',
            title: row['title'],
            url: publicLink(object(row['event_link'])['url']) ?? cityCalendar,
            venue: venue + ' · Edmonton',
            category: row['event_type'],
            dateOnly: !start,
            start: start ? day + 'T' + start : day,
            end: start && end && day === last ? day + 'T' + end : null,
          },
          window,
        );
        if (event) events.push(event);
      }
      return { events, truncated: items.length > limit };
    },
  };
}
