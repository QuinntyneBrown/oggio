// Acceptance Test
// Traces to: L2-001, L2-072
// Description: The public pick uses Toronto time and never invents a price or promotes a past event.
import { describeEvent } from './featured-event';

const event = {
  title: 'Family storytime',
  start: '2026-07-11T00:30:00Z',
  end: '2026-07-11T01:30:00Z',
  venue: 'Riverdale Branch',
  price: 0,
  provider: 'Toronto Public Library',
  url: 'https://tpl.bibliocommons.com/events/0123456789abcdef01234567',
};

it('keeps the local day, times and city after midnight UTC', () => {
  expect(describeEvent(event, Date.parse('2026-07-10T23:00:00Z'))).toMatchObject({
    today: true,
    day: '10',
    weekday: 'Fri',
    when: '8:30 PM – 9:30 PM',
    location: 'Riverdale Branch, Toronto',
    cost: 'Free',
  });
});

it('distinguishes an upcoming event, a known admission price and an unknown price', () => {
  const now = Date.parse('2026-07-09T23:00:00Z');
  expect(
    describeEvent({ ...event, price: 4.5, venue: 'Riverdale Branch, Toronto' }, now),
  ).toMatchObject({
    today: false,
    location: 'Riverdale Branch, Toronto',
    cost: '$4.50',
  });
  expect(describeEvent({ ...event, price: null }, now)?.cost).toBe('Check price');
});

it('hides an event if it has started or the interval is invalid', () => {
  expect(describeEvent(event, Date.parse(event.start))).toBeNull();
  expect(describeEvent({ ...event, end: event.start }, 0)).toBeNull();
  expect(describeEvent({ ...event, start: 'invalid' }, 0)).toBeNull();
});
