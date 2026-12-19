// Acceptance Test
// Traces to: L2-405
// Description: Plain words that name a tag in use become a tag condition, past a small spelling mistake.
import { describe, expect, it } from 'vitest';
import { type PlainContext, writeQuery } from './plain-query';

describe('writeQuery with tags', () => {
  const context: PlainContext = {
    today: '2026-06-12',
    areas: [],
    cities: ['Toronto'],
    activities: ['pottery'],
    categories: ['Family', 'Arts'],
    tags: ['Family Day Out', '18+', 'Rainy day', 'Date Night', 'Free Play'],
  };
  const write = (text: string) => writeQuery(text, context);

  it('reads a tag, not the category inside its name', () => {
    expect(write('Events TOronto with Family Day Out Tag')).toEqual({
      query: 'city IN ("Toronto") AND tag = "Family Day Out"',
      read: [],
      unused: [],
    });
    expect(write('family day out in toronto')?.query).toBe(
      'city IN ("Toronto") AND tag = "Family Day Out"',
    );
    expect(write('family events')?.query).toBe('category IN ("Family")');
  });

  it('passes over spelling, case and spaces, and says what it read', () => {
    expect(write('Famly Day Out tag')).toEqual({
      query: 'tag = "Family Day Out"',
      read: ['“famly day out” is read as the tag “Family Day Out”.'],
      unused: [],
    });
    expect(write('family dayout')?.query).toBe('tag = "Family Day Out"');
    expect(write('tagged as riany day')?.query).toBe('tag = "Rainy day"');
    expect(write('the tag date nigt, free')?.query).toBe('price = 0 AND tag = "Date Night"');
  });

  it('writes several tags and tags to leave out as the Tags filter does', () => {
    expect(write('rainy day and date night, not tagged 18+')?.query).toBe(
      'tag = "Rainy day" AND tag = "Date Night" AND NOT tag IN ("18+")',
    );
    expect(write('pottery without the free play tag')?.query).toBe(
      'activity IN ("pottery") AND NOT tag IN ("Free Play")',
    );
  });

  it('writes nothing in place of a tag that is not in use', () => {
    expect(write('Toronto events with the Family Picnic tag')).toEqual({
      query: 'city IN ("Toronto")',
      read: [],
      unused: ['family', 'picnic', 'tag'],
    });
    expect(write('tagged arts')).toBeNull();
    expect(write('free day')?.query).toBe('price = 0');
  });
});
