// Acceptance Test
// Traces to: L2-144, L2-150
// Description: Draft validation identifies incorrect fields before saving a carousel.
import { describe, expect, it } from 'vitest';
import { validateCarousel } from './carousel-editor-fields';

const draft = {
  kind: 'editorial',
  title: 'Things to do this weekend',
  note: '',
  size: 'standard',
  showFrom: '',
  showUntil: '',
  rule: '',
  signal: '',
  collections: [],
};

describe('carousel draft', () => {
  it('allows a one-day run, a trimmed 40-character title and an 80-character note', () => {
    expect(
      validateCarousel({
        ...draft,
        title: '  ' + 'a'.repeat(40) + '  ',
        note: 'b'.repeat(80),
        showFrom: '2026-12-15',
        showUntil: '2026-12-15',
      }),
    ).toEqual({});
  });

  it('needs a collection only when collections fill it', () => {
    expect(validateCarousel(draft)).toEqual({});
    const filled = { ...draft, kind: 'collections' };
    expect(validateCarousel(filled)).toEqual({
      collections: 'Choose 1 to 5 published or scheduled collections.',
    });
    expect(validateCarousel({ ...filled, collections: ['c1'] })).toEqual({});
  });

  it('needs 1 to 10 tags and something to show when tags fill it (L2-412)', () => {
    const tags = { ...draft, kind: 'tags', tags: ['Date Night'], shows: ['events'] };
    expect(validateCarousel(tags)).toEqual({});
    expect(validateCarousel({ ...tags, tags: [], shows: [] })).toEqual({
      tags: 'Choose 1 to 10 tags.',
      shows: 'Choose at least one of events, films and restaurants.',
    });
    const eleven = Array.from({ length: 11 }, (_, n) => 'Tag ' + n);
    expect(validateCarousel({ ...tags, tags: eleven }).tags).toBe('Choose 1 to 10 tags.');
  });

  it('needs a query that can be read when a query fills it (L2-413)', () => {
    const query = { ...draft, kind: 'query', query: 'startTime >= 17:00', shows: ['events'] };
    expect(validateCarousel(query)).toEqual({});
    expect(validateCarousel({ ...query, query: '  ' }).query).toBe('Enter a query.');
    expect(validateCarousel({ ...query, query: 'titel = "Fox"' }).query).toMatch(/\(column 1\)$/);
    expect(validateCarousel({ ...query, query: 'eligible = true' }).query).toMatch(
      /needs a household/,
    );
    expect(validateCarousel({ ...query, shows: [] }).shows).toBe(
      'Choose at least one of events, films and restaurants.',
    );
  });

  it('reports all the fields that need correcting', () => {
    const errors = validateCarousel({
      ...draft,
      title: '  ',
      note: 'n'.repeat(81),
      showFrom: '2026-12-16',
      showUntil: '2026-12-15',
    });
    expect(errors.title).toMatch(/title/);
    expect(errors.note).toMatch(/80/);
    expect(errors.showUntil).toMatch(/Show from/);
    expect(validateCarousel({ ...draft, title: 'a'.repeat(41) }).title).toMatch(/40/);
  });

  it.each([
    ['personInterest', 'Because {name} loves {interest}', ''],
    ['childrenTogether', 'For {children} together', 'Ages {ages}'],
    ['faith', 'Because you’re {faith}', ''],
    ['goodFits', 'Great fits for your family', ''],
    ['somethingYouSaved', 'Because you saved {saved}', ''],
    ['aNightOut', 'Just the two of you', 'You booked a sitter {when}'],
  ])('accepts the placeholders for %s', (signal, title, note) => {
    expect(validateCarousel({ ...draft, kind: 'personal', signal, title, note })).toEqual({});
  });

  it('requires each placeholder in its own field and rejects unsupported names', () => {
    const personal = { ...draft, kind: 'personal' };
    const missing = validateCarousel({
      ...personal,
      signal: 'personInterest',
      title: 'For {name}',
      note: '{interest}',
    });
    expect(missing.title).toContain('{interest}');
    expect(validateCarousel({ ...personal, signal: 'aNightOut' }).note).toContain('{when}');
    expect(validateCarousel({ ...personal, signal: 'somethingYouSaved' }).title).toContain(
      '{saved}',
    );
    expect(
      validateCarousel({ ...personal, signal: 'goodFits', note: '{other}' }).note,
    ).toBeTruthy();
    expect(
      validateCarousel({ ...personal, signal: 'faith', title: '{{faith}}' }).title,
    ).toBeTruthy();
  });
});
