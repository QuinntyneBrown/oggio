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
