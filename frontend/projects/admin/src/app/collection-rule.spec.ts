// Acceptance Test
// Traces to: L2-328
// Description: The browser reads a collection's rule as the server does. Both check the same table of rules, answers and messages.
import { describe, it, expect } from 'vitest';
import shared from '../../../../../backend/tests/Oggio.Tests/Fixtures/collection-rules.json';
import { compile } from './event-query';
import type { PickedEvent } from './carousels-api';

const events = shared.events.map(({ id, title, venue, score, ...facts }): PickedEvent => ({
  id,
  title,
  venue,
  score,
  day: '',
  photo: null,
  time: '',
  cost: '',
  facts: {
    ...facts,
    distance: null,
    driveMinutes: null,
    reason: null,
    checkedAt: shared.today + ' 08:00',
  },
}));

describe('a collection’s rule', () => {
  it.each(shared.rules)('chooses the events of $rule', ({ rule, ids }) => {
    const found = compile(rule, 'collection').run(events, () => false);
    expect(found.map((event) => event.id)).toEqual(ids);
  });
  it.each(shared.problems)('explains $message', ({ rule, message }) => {
    let found = '';
    try {
      compile(rule, 'collection');
    } catch (error) {
      found = (error as Error).message;
    }
    expect(found).toBe(message);
  });
  it('keeps the household fields in the event picker', () => {
    for (const q of ['eligible = true', 'driveMinutes <= 30 FROM "M5V"', 'ORDER BY occasion DESC'])
      expect(() => compile(q)).not.toThrow();
  });
});
