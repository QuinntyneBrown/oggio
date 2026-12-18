// Acceptance Test
// Traces to: L2-250, L2-394, L2-396
// Description: Compile the editor's query once and order a fixed catalogue with explicit unknowns.
import { describe, it, expect } from 'vitest';
import { compile } from './event-query';
import { datePresets, EventSearch } from './event-search';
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
  it('orders by the highest price and the biggest occasion, with unknown prices last', () => {
    const facts = card.facts!;
    const concert = {
      ...card,
      id: 'concert',
      title: 'Winter festival concert',
      facts: { ...facts, activity: ['Music'], category: 'Music', price: 25 },
    };
    const swims = [1, 2, 3, 4].map((n) => ({
      ...card,
      id: 'swim' + n,
      title: 'Leisure swim Pool ' + n,
      facts: { ...facts, price: n },
    }));
    const list = [...swims, unknown, concert];
    const ids = (q: string) =>
      compile(q)
        .run(list, () => true)
        .map((e) => e.id);
    expect(ids('ORDER BY price DESC')).toEqual([
      'concert',
      'swim4',
      'swim3',
      'swim2',
      'swim1',
      'u',
    ]);
    // A one-off ticketed concert leads. Sessions of one drop-in keep their order by start.
    expect(ids('ORDER BY occasion DESC')).toEqual([
      'concert',
      'u',
      'swim1',
      'swim2',
      'swim3',
      'swim4',
    ]);
    expect(ids('occasion >= 5')).toEqual(['concert']);
  });
  it('reads where drives start and keeps it out of the criteria', () => {
    const query = compile('driveMinutes <= 60 FROM "m5v2t6" ORDER BY driveMinutes ASC');
    expect(query.origin).toBe('M5V 2T6');
    expect(query.terms).toEqual(['driveMinutes <= 60']);
    expect(compile('from "K1P"').origin).toBe('K1P');
    expect(compile('price = 0').origin).toBeNull();
    // An address is read by the postal code it holds (L2-396 criterion 9).
    expect(compile('driveMinutes <= 15 FROM "301 Front St W, Toronto, ON M5V 2T6"').origin).toBe(
      'M5V 2T6',
    );
    expect(compile('FROM "100 queen st w, toronto on m5h2n2, Canada"').origin).toBe('M5H 2N2');
    expect(() => compile('FROM "301 Front St W, Toronto"')).toThrow(
      /Use a postal code, or an address with its postal code.*\(column 6\)$/,
    );
    for (const q of [
      'FROM Toronto',
      'FROM "12345"',
      'price = 0 FROM "M5V 2T',
      'FROM "M5V" price = 0',
    ])
      expect(() => compile(q), q).toThrow(/column/);
  });
  it('builds a date range and an hour’s drive from a postal code as removable criteria', () => {
    const search = new EventSearch();
    search.setLimit('driveMinutes', '<=', 30);
    search.range('2026-06-13', '2026-06-20');
    expect(search.days()).toEqual({ from: '2026-06-13', to: '2026-06-20' });
    search.range('', '2026-06-14');
    expect(search.near('nowhere')).toBe(false);
    expect(search.near('k1p 1j1')).toBe(true);
    expect(search.current()).toBe(
      'date <= "2026-06-14" AND driveMinutes <= 60 FROM "K1P 1J1" ORDER BY startTime ASC',
    );
    search.sort('price DESC');
    expect(search.applied().origin).toBe('K1P 1J1');
    search.leave();
    expect(search.current()).toBe(
      'date <= "2026-06-14" AND driveMinutes <= 60 ORDER BY price DESC',
    );
    expect(search.applied().run([card], () => true)).toEqual([card]);
  });
  it('counts the weekend and the days ahead from today', () => {
    const days = (today: string, label: string) => {
      const { from, to } = datePresets(today).find((preset) => preset.label === label)!;
      return [from, to];
    };
    // Wednesday, Saturday, Sunday, and across the end of a year.
    expect(days('2026-06-10', 'This weekend')).toEqual(['2026-06-13', '2026-06-14']);
    expect(days('2026-06-13', 'This weekend')).toEqual(['2026-06-13', '2026-06-14']);
    expect(days('2026-06-14', 'This weekend')).toEqual(['2026-06-14', '2026-06-14']);
    expect(days('2026-12-30', 'Next 7 days')).toEqual(['2026-12-30', '2027-01-05']);
  });
  it('keeps a filter in its place, and a hand-written condition as it is', () => {
    const search = new EventSearch();
    search.apply('price = 0 OR score >= 80');
    search.setLimit('driveMinutes', '<=', 30);
    expect(search.current()).toBe(
      '(price = 0 OR score >= 80) AND driveMinutes <= 30 ORDER BY startTime ASC',
    );
    search.apply('category = "Art" AND category IN (null) AND score >= 60');
    search.toggleValue('category', 'Music');
    search.toggleValue('category', 'art');
    expect(search.current()).toBe(
      'category IN ("Music") AND category IN (null) AND score >= 60 ORDER BY startTime ASC',
    );
    expect(search.chips().map((chip) => chip.label)).toEqual([
      'Music',
      'category IN (null)',
      'Score 60+',
    ]);
  });
  it('orders 5,000 events in under 200 ms', () => {
    const query = compile(example);
    const many = Array.from({ length: 5000 }, (_, i) => ({ ...rows[i % 3], id: String(i) }));
    const start = performance.now();
    const found = query.run(many, () => true);
    expect(performance.now() - start).toBeLessThan(200);
    expect(found).toHaveLength(3333);
  });

  // L2-396: staff's tags are one more text field, in every scope.
  it('reads tags with AND, OR and NOT, and suggests the tags in use', () => {
    const tagged = [
      { ...ice, facts: { ...ice.facts, tags: ['Date Night', '18+'] } },
      { ...unknown, facts: { ...unknown.facts, tags: ['Rainy day'] } },
      card,
    ];
    const find = (q: string, scope: 'picker' | 'events' | 'collection' = 'picker') =>
      compile(q, scope)
        .run(tagged, () => true)
        .map((e) => e.id);
    expect(find('tag = "date night" AND tag = "18+"')).toEqual(['ice']);
    expect(find('tag = "Date Night" OR tag = "Rainy day"', 'events')).toEqual(['u', 'ice']);
    expect(find('NOT tag IN ("18+", "Hidden gem")', 'collection')).toEqual(['u', 'swim']);
    expect(find('tag = null')).toEqual(['swim']);
    expect(find('tag = "Nobody"')).toEqual([]);
    expect(find('tag = "Rainy day" AND driveMinutes <= 30 FROM "M5V"')).toEqual(['u']);
    const words = new EventSearch().words(tagged);
    expect(words.fields.get('tag')).toBe('Tag');
    expect(words.values('tag')).toEqual(['"18+"', '"Date Night"', '"Rainy day"', 'null']);
  });

  // L2-394 criterion 7: the Tags filter writes tag conditions, so Filters and Query stay interchangeable.
  it('writes the Tags filter as tag conditions and reads them back', () => {
    const search = new EventSearch('events');
    search.apply('price = 0');
    search.setTags({ must: ['Date Night', '18+'], not: [], match: 'all' });
    expect(search.applied().terms.join(' AND ')).toBe(
      'price = 0 AND tag = "Date Night" AND tag = "18+"',
    );
    expect(search.tagChoice()).toEqual({ must: ['Date Night', '18+'], not: [], match: 'all' });
    search.setTags({ must: ['Date Night', '18+'], not: ['Expensive'], match: 'any' });
    expect(search.applied().terms.join(' AND ')).toBe(
      'price = 0 AND tag IN ("Date Night", "18+") AND NOT tag IN ("Expensive")',
    );
    expect(search.tagChoice()).toEqual({
      must: ['Date Night', '18+'],
      not: ['Expensive'],
      match: 'any',
    });
    expect(search.chips().map((chip) => chip.label)).toEqual([
      'Free',
      'Tag: Date Night or 18+',
      'Not tagged: Expensive',
    ]);
    // One must-have is the same either way, so it is written as an equality.
    search.setTags({ must: ['18+'], not: ['Expensive'], match: 'any' });
    expect(search.applied().terms.join(' AND ')).toBe(
      'price = 0 AND tag = "18+" AND NOT tag IN ("Expensive")',
    );
    expect(search.tagChoice().match).toBe('all');
    search.chips()[2].remove();
    expect(search.tagChoice()).toEqual({ must: ['18+'], not: [], match: 'all' });
    // A query typed by hand is read the same way.
    search.apply('tag = "a" AND not tag = "b" AND price = 0');
    expect(search.tagChoice()).toEqual({ must: ['a'], not: ['b'], match: 'all' });
    search.setTags({ must: [], not: [], match: 'all' });
    expect(search.applied().terms.join(' AND ')).toBe('price = 0');
  });
});
