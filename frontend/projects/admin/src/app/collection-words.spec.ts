// Acceptance Test
// Traces to: L2-325, L2-326, L2-328, L2-329, L2-330
// Description: The address shown while a name is typed is the one the server makes, and edits read in plain words. Each page section reads by its title and source.
import { describe, expect, it } from 'vitest';
import {
  detailProblems,
  editedWhen,
  nameProblem,
  newSection,
  publishProblems,
  sectionTitle,
  slugFrom,
  slugTyped,
  sourceName,
} from './collection-words';

describe('slugFrom', () => {
  it.each([
    ['Été à la plage & more!', 'ete-a-la-plage-more'],
    ['  Ice -- cream  ', 'ice-cream'],
    ['Straße 9', 'stra-e-9'],
    [
      'A sixty character address stops here and does not go on past it',
      'a-sixty-character-address-stops-here-and-does-not-go-on-past',
    ],
    ['夏祭り', ''],
  ])('makes the address of %s', (name, slug) => expect(slugFrom(name)).toBe(slug));
});

describe('nameProblem', () => {
  it.each([
    ['', 'Enter a name.'],
    ['  ', 'Enter a name.'],
    ['A!', 'Use at least 3 letters or numbers.'],
    ['Zoo', ''],
  ])('answers "%s" with "%s"', (name, problem) => expect(nameProblem(name)).toBe(problem));
});

describe('slugTyped', () => {
  it.each([
    ['Été 2027!', 'ete2027'],
    ['rainy-day-', 'rainy-day-'],
    ['a/b_c', 'abc'],
  ])('keeps only what an address can hold of %s', (typed, slug) =>
    expect(slugTyped(typed)).toBe(slug),
  );
});

describe('detailProblems', () => {
  const details = {
    name: 'Summer',
    slug: 'summer',
    sections: [newSection('text')],
    mode: 'rule' as const,
    rule: ' price = 0 ',
  };
  it.each([
    [{}, {}],
    [{ name: ' ' }, { name: 'Enter a name.' }],
    [{ rule: '' }, {}],
    [{ rule: 'price =' }, { rule: 'Enter a value for price. (column 8)' }],
    [{ rule: 'price =', mode: 'picked' as const }, {}],
    [{ slug: 'ab' }, { slug: 'Use 3 to 60 characters.' }],
    [{ slug: 'a'.repeat(61) }, { slug: 'Use 3 to 60 characters.' }],
    [{ slug: 'summer-' }, { slug: 'Start and end with a letter or number.' }],
    [{ slug: '-summer' }, { slug: 'Start and end with a letter or number.' }],
  ])('answers %j with %j', (change, problems) =>
    expect(detailProblems({ ...details, ...change })).toEqual(problems),
  );
  it('names the section whose carousel shows too few or too many events', () => {
    const of = (limit: number) => ({ ...newSection('carousel'), limit });
    expect(detailProblems({ ...details, sections: [of(1), of(0), of(30), of(31)] })).toEqual({
      'sections.1.limit': 'Show 1 to 30 events.',
      'sections.3.limit': 'Show 1 to 30 events.',
    });
  });
  it('names the section whose query cannot be read', () => {
    const of = (query: string, source = 'query') => ({ ...newSection('carousel'), source, query });
    expect(
      detailProblems({
        ...details,
        sections: [of(''), of('price = 0'), of('price ='), of('price =', 'self')],
      }),
    ).toEqual({ 'sections.2.query': 'Enter a value for price. (column 8)' });
  });
});

describe('publishProblems', () => {
  const draft = {
    name: 'Summer',
    tagline: 'Beaches',
    intro: '',
    slug: 'summer',
    hero: { photoId: 'p', alt: 'A beach', focus: 'middle' as const },
    events: [],
    mode: 'picked' as const,
    rule: '',
    sections: [{ ...newSection('text'), heading: 'Before you go', text: 'Pack water.' }],
  };
  const nothing = 'No section shows anything yet. Choose events or add a text.';
  const from = (source: string) => [{ ...newSection('carousel'), source }];
  it('finds nothing missing from a finished page', () =>
    expect(publishProblems(draft, [])).toEqual({}));
  it('lists everything in the order of the form', () =>
    expect(
      Object.entries(
        publishProblems(
          {
            ...draft,
            name: '',
            tagline: ' ',
            slug: '',
            hero: null,
            sections: [newSection('featured'), newSection('text')],
          },
          [],
        ),
      ),
    ).toEqual([
      ['name', 'Enter a name.'],
      ['tagline', 'Enter a tagline.'],
      ['slug', 'Use 3 to 60 characters.'],
      ['hero', 'Choose a hero image.'],
      ['sections.0.eventId', 'Choose an event.'],
      ['sections.0.why', 'Say why you picked it.'],
      ['sections.1.heading', 'Enter a heading.'],
      ['sections.1.text', 'Enter some text.'],
    ]));
  it('needs words for the hero', () =>
    expect(publishProblems({ ...draft, hero: { ...draft.hero, alt: ' ' } }, [])).toEqual({
      alt: 'Enter alt text.',
    }));
  it.each([
    [[newSection('signup')]],
    [from('self')],
    [from('c1')],
    [from('gone')],
    [[{ ...newSection('featured'), eventId: 'ended', why: 'Fun.' }]],
  ])('needs a section that shows something', (sections) =>
    expect(
      publishProblems({ ...draft, sections }, [{ id: 'c1', name: 'A', events: 0, photos: [] }]),
    ).toEqual({ sections: nothing }),
  );
  it('needs a query, and one that finds something', () => {
    const of = (query: string) => [{ ...newSection('carousel'), source: 'query', query }];
    expect(publishProblems({ ...draft, sections: of(' ') }, [])).toEqual({
      'sections.0.query': 'Enter a query.',
    });
    const asked = { ...draft, sections: of(' price = 0 ') };
    expect(publishProblems(asked, [])).toEqual({});
    expect(publishProblems(asked, [], (query) => (query === 'price = 0' ? 3 : 0))).toEqual({});
    expect(publishProblems(asked, [], () => 0)).toEqual({ sections: nothing });
  });
  it('counts the events of another collection', () =>
    expect(
      publishProblems({ ...draft, sections: from('c1') }, [
        { id: 'c1', name: 'A', events: 2, photos: [] },
      ]),
    ).toEqual({}));
});

describe('a page section', () => {
  it('is called by its title, or by what it still needs', () => {
    expect(sectionTitle(newSection('carousel'))).toBe('New carousel');
    expect(sectionTitle({ ...newSection('carousel'), title: ' ' })).toBe('Untitled carousel');
    expect(sectionTitle(newSection('text'))).toBe('Untitled text');
    expect(sectionTitle(newSection('signup'))).toBe('Get updates');
    expect(sectionTitle(newSection('featured'))).toBe('Choose an event');
    expect(sectionTitle({ ...newSection('featured'), eventId: 'e1' })).toBe('This event has ended');
  });
  it('says where its events come from', () => {
    expect(sourceName('self', [])).toBe('this collection');
    expect(sourceName('query', [])).toBe('a query');
    expect(sourceName('c1', [{ id: 'c1', name: 'Rainy Days', events: 0, photos: [] }])).toBe(
      'Rainy Days',
    );
    expect(sourceName('c2', [])).toBe('a collection that isn’t published');
  });
});

describe('editedWhen', () => {
  // Saturday 13 June, 11 AM in Toronto.
  const now = new Date('2026-06-13T15:00:00Z');
  it.each([
    ['2026-06-13T14:59:40Z', 'just now'],
    ['2026-06-13T14:59:00Z', '1 minute ago'],
    ['2026-06-13T14:30:00Z', '30 minutes ago'],
    ['2026-06-13T12:00:00Z', '3 hours ago'],
    ['2026-06-13T05:00:00Z', '10 hours ago'],
    ['2026-06-12T22:00:00Z', 'yesterday'],
    ['2026-06-12T05:00:00Z', 'yesterday'],
    ['2026-06-11T15:00:00Z', '11 Jun'],
    ['2025-06-11T15:00:00Z', '11 Jun 2025'],
  ])('reads %s as %s', (at, words) => expect(editedWhen(at, now)).toBe(words));
});
