// Acceptance Test
// Traces to: L2-293, L2-294
// Description: Find an event's ID in its address, and word its facts.
import {
  eventAddress,
  eventDay,
  eventDayLong,
  eventIdOf,
  eventPrice,
  eventTime,
  eventWhen,
} from './event-page';

it('reads only the ID from an address, so old words still find the event', () => {
  expect(eventIdOf('animal-tales-storytime-3f9a1c2b4d5e6f70')).toBe('3f9a1c2b4d5e6f70');
  expect(eventIdOf('3f9a1c2b4d5e6f70')).toBe('3f9a1c2b4d5e6f70');
  for (const slug of [
    '',
    'storytime',
    'storytime3f9a1c2b4d5e6f70',
    'x-3F9A1C2B4D5E6F70',
    'x-3f9a1c2b4d5e6f7',
  ])
    expect(eventIdOf(slug)).toBeNull();
  expect(eventAddress('swim-pool-3f9a1c2b4d5e6f70')).toBe(
    'https://oggio.ca/e/swim-pool-3f9a1c2b4d5e6f70',
  );
});

it('words the day, time and price in the event’s own zone, whatever the browser’s', () => {
  const start = '2026-06-13T11:00:00-04:00';
  expect(eventDay(start)).toBe('Sat 13 June');
  expect(eventDayLong(start)).toBe('Saturday 13 June');
  expect(eventDayLong('2026-09-30T10:30:00-04:00')).toBe('Wednesday 30 September');
  expect(eventTime(start)).toBe('11:00 AM');
  expect(eventTime('2026-06-13T00:05:00-04:00')).toBe('12:05 AM');
  expect(eventTime('2026-06-13T12:30:00+05:30')).toBe('12:30 PM');
  expect(eventWhen(start, '2026-06-13T11:45:00-04:00')).toBe('Sat 13 June · 11:00 AM – 11:45 AM');
  expect(eventWhen('2026-09-30T10:30:00-04:00')).toBe('Wed 30 September · 10:30 AM · end unlisted');
  expect(eventPrice(0)).toBe('Free');
  expect(eventPrice(6)).toBe('From $6');
  expect(eventPrice(16.5)).toBe('From $16.50');
  expect(eventPrice(undefined)).toBe('Check price');
  expect(eventPrice(6, false)).toBe('$6');
});
