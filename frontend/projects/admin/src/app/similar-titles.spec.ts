// Acceptance Test
// Traces to: L2-404
// Description: Similar titles are worked out by fixed rules over the loaded list.
import { describe, expect, it } from 'vitest';
import { similarTitles } from './similar-titles';
import type { PickedEvent } from './carousels-api';

const event = (id: string, title: string, category: string | null, activity: string[] = []) =>
  ({
    id,
    title,
    day: 'Sat 13 Jun',
    venue: 'Birch Community Centre',
    photo: null,
    score: null,
    time: '',
    cost: '',
    facts: { category, activity } as PickedEvent['facts'],
  }) as PickedEvent;

describe('similarTitles (L2-404)', () => {
  const list = [
    event('s1', 'Leisure Swim', 'Sport', ['Swimming']),
    event('s2', 'leisure swim', 'Sport', ['Swimming']),
    event('k1', 'Leisure Skate', 'Sport'),
    event('k2', 'Leisure Skate', 'Sport'),
    event('b1', 'Basketball', null),
    event('b2', 'Basketball', null),
    event('g1', 'Open Gym', 'Sport'),
    event('t1', 'Track', 'Sport'),
    event('h1', 'Winter Hockey Tournament', 'Sport'),
    event('p1', 'Pottery class', 'Arts'),
    event('c1', 'Charlie Brown Christmas', 'Music', ['Music']),
  ];

  it('proposes recurring titles of the same category or topic, most common first', () => {
    const { titles, found } = similarTitles(list[0], list);
    expect(found).toBe(true);
    // Basketball has no category but shares the Sports topic. Track is in the list once and is no drop-in.
    expect(titles).toEqual([
      { title: 'Leisure Swim', count: 2 },
      { title: 'Basketball', count: 2 },
      { title: 'Leisure Skate', count: 2 },
      { title: 'Open Gym', count: 1 },
    ]);
  });

  it('leaves out one-off occasions and other kinds, and offers the title alone when nothing is alike', () => {
    expect(similarTitles(list[10], list)).toEqual({
      titles: [{ title: 'Charlie Brown Christmas', count: 1 }],
      found: false,
    });
    expect(similarTitles(list[9], list).found).toBe(false);
  });

  it('keeps to the limit', () => {
    expect(similarTitles(list[0], list, 2).titles.map((t) => t.title)).toEqual([
      'Leisure Swim',
      'Basketball',
    ]);
  });
});
