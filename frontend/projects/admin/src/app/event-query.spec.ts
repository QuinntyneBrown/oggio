// Acceptance Test
// Traces to: L2-250
// Description: Compile the editor's query once and order a fixed catalogue with explicit unknowns.
import { describe, it, expect } from 'vitest';
import { compile } from './event-query';
import type { PickedEvent } from './carousels-api';

const card: PickedEvent = {
  id: 'swim',
  title: 'Family swim',
  venue: 'Lake',
  day: 'Sat',
  photo: null,
  score: null,
  time: '4:30 PM',
  cost: 'Free',
  facts: {
    date: '2026-06-13',
    startTime: '16:30',
    category: 'Sport',
    city: 'Toronto',
    organiser: 'Maple',
    driveMinutes: 25,
    distance: 8,
    activity: ['Swimming'],
    minAge: 3,
    maxAge: 10,
    price: 0,
    verified: true,
    reason: null,
    checkedAt: '2026-06-13 13:00',
  },
};
const example =
  'date = today AND startTime > "16:00" AND price = 0 AND activity IN ("Swimming", "Skating") AND driveMinutes <= 30 AND eligible = true ORDER BY startTime ASC';
const ice = {
  ...card,
  id: 'ice',
  score: 42,
  facts: { ...card.facts!, activity: ['Skating'], startTime: '17:00' },
};
const unknown = { ...card, id: 'u', facts: { ...card.facts!, price: null } };
const rows = [ice, unknown, card];
const search = (q: string) =>
  compile(q)
    .run(rows, () => true)
    .map((e) => e.id);

describe('event query', () => {
  it('compares dates, times, cost and activity, with NOT before AND before OR', () => {
    expect(search(example)).toEqual(['swim', 'ice']);
    expect(search('NOT (price = null OR score = null) AND score < 60')).toEqual(['ice']);
    expect(
      search('price = null OR score < 60 AND NOT activity = "Swimming" ORDER BY score DESC'),
    ).toEqual(['ice', 'u']);
    expect(
      search(
        'text ~ "MAPLE" AND age = 8 AND verified = true AND city = "toronto" AND distance <= 10',
      ),
    ).toHaveLength(3);
    expect(search('price != 0')).toEqual([]);
    expect(search('price = 0 AND score = null')).toEqual(['swim']);
    expect(compile('eligible = true').run(rows, () => false)).toEqual([]);
  });
  it('rejects unsupported input with a location', () => {
    for (const q of [
      'price = "free"',
      'foo = 0',
      'date = 2026-02-31',
      'startTime = "26:00"',
      'eligible > true',
      'age = -1',
      'score > 101',
      'title IN ()',
      'title = "unclosed',
      'price = 0 OR',
      '(price = 0',
      'ORDER BY title SIDE',
      'NOT '.repeat(13) + 'verified = true',
      'x'.repeat(2001),
    ])
      expect(() => compile(q), q).toThrow(/column/);
  });
  it('orders 5,000 events in under 200 ms', () => {
    const query = compile(example);
    const many = Array.from({ length: 5000 }, (_, i) => ({ ...rows[i % 3], id: String(i) }));
    const start = performance.now();
    const found = query.run(many, () => true);
    expect(performance.now() - start).toBeLessThan(200);
    expect(found).toHaveLength(3333);
  });
});
