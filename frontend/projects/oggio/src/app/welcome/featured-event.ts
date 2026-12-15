import type { FeaturedEvent } from '@oggio/api';

// Times belong to the venue, regardless of the browser's time zone.
const timeZone = 'America/Toronto';
const date = new Intl.DateTimeFormat('en-CA', { timeZone, dateStyle: 'full' });
const weekday = new Intl.DateTimeFormat('en-CA', { timeZone, weekday: 'short' });
const day = new Intl.DateTimeFormat('en-CA', { timeZone, day: 'numeric' });
const time = new Intl.DateTimeFormat('en-US', { timeZone, hour: 'numeric', minute: '2-digit' });
const dollars = new Intl.NumberFormat('en-CA', { style: 'currency', currency: 'CAD' });

export function describeEvent(event: FeaturedEvent, now: number) {
  const start = Date.parse(event.start);
  const end = Date.parse(event.end);
  if (!(start > now && end > start)) return null;

  const today = date.format(start) === date.format(now);
  return {
    ...event,
    today,
    date: date.format(start),
    day: day.format(start),
    weekday: weekday.format(start),
    when: time.format(start) + ' – ' + time.format(end),
    cost:
      event.price == null
        ? 'Check price'
        : event.price === 0
          ? 'Free'
          : dollars.format(event.price),
    location: /\bToronto\b/i.test(event.venue) ? event.venue : event.venue + ', Toronto',
  };
}
