// Acceptance Test
// Traces to: L2-393
// Description: An editor adds and removes the tags of a restaurant, an event and a film. The field suggests tags in use, saves at once and says what is wrong.
import { expect, test } from '../fixtures/admin-films';
import { appearances } from '../fixtures/reflow';

test.beforeEach(({ api }) => {
  api.restaurants = [
    {
      id: '1',
      slug: 'pasta-corner',
      name: 'Pasta Corner',
      cuisine: 'Italian',
      area: 'Centretown',
      priceRange: 2,
      address: '1 Main St',
      status: 'published',
      updatedAt: '2026-12-18T09:00:00Z',
    },
  ];
  api.tags = {
    'restaurant/1': ['Date Night', 'Hidden gem'],
    'restaurant/2': ['Rainy day', 'Date Night', 'Birthday-worthy'],
    'event/a': ['Rainy day', 'Date Night', '18+', 'New and exciting', 'Toddler-friendly'],
    'event/b': ['Rainy day', '18+', 'Expensive', 'Raincoat needed'],
    'film/9': ['Rainy day'],
  };
});

test('shows a restaurant’s tags and suggests the tags in use (L2-393)', async ({ tagField }) => {
  await tagField.open('/restaurants/1');
  const { tags } = tagField;
  await expect(tags.label).toHaveText('Tags Admin only');
  await expect(tags.chips).toHaveText(['Date Night', 'Hidden gem']);
  await expect(tags.hint).toHaveText('Only admins see tags. Use them to find and group things.');
  await expect(tags.remover('Date Night')).toBeVisible();

  // Up to six tags the restaurant does not carry, most used first, each with how many items carry it.
  await tags.key('ArrowDown');
  await expect(tags.box).toHaveAttribute('aria-expanded', 'true');
  await expect(tags.list).toBeVisible();
  await expect(tags.options).toHaveText([
    /Rainy day\s*4 tagged/,
    /18\+\s*2 tagged/,
    /Birthday-worthy\s*1 tagged/,
    /Expensive\s*1 tagged/,
    /New and exciting\s*1 tagged/,
    /Raincoat needed\s*1 tagged/,
  ]);

  // Typing narrows them, whatever the case. Those that start with the text come first.
  await tags.type('RAIN');
  await expect(tags.options).toHaveText([/Rainy day/, /Raincoat needed/, /Create tag “RAIN”/]);
  await tags.type('e');
  await expect(tags.options.first()).toHaveText(/Expensive/);
  await expect(tags.count).toHaveText('1/60');
});

test('adds with Enter, a comma or a click, and removes with the cross or Backspace (L2-393)', async ({
  api,
  tagField,
}) => {
  await tagField.open('/restaurants/1');
  const { tags } = tagField;
  await tags.type('rainy DAY');
  await tags.key('Enter');
  // A tag already in use is added in its stored spelling, and the box clears.
  await expect(tags.chips).toHaveText(['Date Night', 'Hidden gem', 'Rainy day']);
  await expect(tags.box).toHaveValue('');
  await expect(tags.said).toHaveText('Tags saved');
  expect(api.tagsSent.at(-1)).toEqual({
    item: 'restaurant/1',
    tags: ['Date Night', 'Hidden gem', 'Rainy day'],
  });

  await tags.type('  Sitter   needed ');
  await expect(tags.options.last()).toHaveText('Create tag “Sitter needed”');
  await tags.key(',');
  await expect(tags.chips).toHaveCount(4);
  await expect(tags.chips.last()).toHaveText('Sitter needed');

  // The arrow keys move through the suggestions and Enter takes the one they are on.
  await tags.type('ex');
  await tags.key('ArrowDown');
  await expect(tags.options.first()).toHaveAttribute('aria-selected', 'true');
  await tags.key('Enter');
  await expect(tags.chips.last()).toHaveText('Expensive');
  await tags.key('ArrowDown');
  await tags.choose(/18\+/);
  await expect(tags.chips.last()).toHaveText('18+');

  // Escape closes the suggestions. Backspace in the empty box removes the last tag.
  await tags.type('ra');
  await tags.key('Escape');
  await expect(tags.box).toHaveAttribute('aria-expanded', 'false');
  await tags.type('');
  await tags.key('Backspace');
  await expect(tags.chips).toHaveCount(5);
  await tags.remove('Date Night');
  await expect(tags.chips).toHaveText(['Hidden gem', 'Rainy day', 'Sitter needed', 'Expensive']);
  await expect
    .poll(() => api.tags['restaurant/1'])
    .toEqual(['Hidden gem', 'Rainy day', 'Sitter needed', 'Expensive']);
  // A tag the restaurant carries is not added twice.
  await tags.type('hidden GEM');
  await tags.key('Enter');
  await expect(tags.chips).toHaveCount(4);
});

test('says what is wrong with a tag and when a save fails (L2-393)', async ({ api, tagField }) => {
  await tagField.open('/restaurants/1');
  const { tags } = tagField;
  const sent = api.tagsSent.length;
  await tags.type('x'.repeat(61));
  await expect(tags.problem).toHaveText('Keep a tag to 60 characters.');
  await expect(tags.count).toHaveText('61/60');
  await expect(tags.box).toHaveAttribute('aria-invalid', 'true');
  await tags.key('Enter');
  await expect(tags.chips).toHaveCount(2);
  await tags.type('one, two');
  await expect(tags.problem).toHaveText('A tag can’t contain a comma or a line break.');
  await tags.key('Enter');
  expect(api.tagsSent.length).toBe(sent);

  // A failed save puts the tags back as they are stored.
  await tags.type('Rainy day');
  await expect(tags.problem).toBeHidden();
  api.tagsFail = true;
  await tags.key('Enter');
  await expect(tags.problem).toHaveText('Tags weren’t saved. Try again.');
  await expect(tags.chips).toHaveText(['Date Night', 'Hidden gem']);
  await tags.type('Rainy day');
  await tags.key('Enter');
  await expect(tags.chips).toHaveText(['Date Night', 'Hidden gem', 'Rainy day']);
  await expect(tags.problem).toBeHidden();
});

test('a new restaurant has no Tags field until it is saved (L2-393)', async ({ tagField }) => {
  await tagField.open('/restaurants/new');
  await expect(tagField.name).toBeVisible();
  await expect(tagField.fields).toHaveCount(0);
});

test('tags an event on its details page (L2-393)', async ({ api, tagField }) => {
  const id = api.data.events[0].id;
  api.tags['event/' + id] = ['Toddler-friendly'];
  await tagField.open(`/events/${id}/details`);
  const { tags } = tagField;
  await expect(tags.chips).toHaveText(['Toddler-friendly']);
  await tags.type('Date night');
  await tags.key('Enter');
  await expect(tags.chips).toHaveText(['Toddler-friendly', 'Date Night']);
  await expect.poll(() => api.tags['event/' + id]).toEqual(['Toddler-friendly', 'Date Night']);
});

test('tags a film on Film feed (L2-393)', async ({ api, films, tagField }) => {
  films.suffix = '3f9a';
  films.tags = { 5: ['Rainy day'] };
  api.tags['film/5'] = ['Rainy day'];
  await tagField.open('/jobs/films');
  const film = tagField.film('The Kite Makers');
  await expect(film.shown).toHaveText('Rainy day');
  await film.edit();
  await expect(film.tags.box).toBeFocused();
  await film.tags.type('Date Night');
  await film.tags.key('Enter');
  await expect.poll(() => api.tags['film/5']).toEqual(['Rainy day', 'Date Night']);
  await film.done();
  await expect(film.shown).toHaveText('Rainy dayDate Night');
  await expect(film.field).toHaveCount(0);
});

for (const [name, size] of [
  ['390 px', { width: 390, height: 844 }],
  ['1280 px', { width: 1280, height: 900 }],
] as const)
  for (const appearance of [appearances[0], appearances[2]])
    test(`the Tags field fits at ${name} in the ${appearance.name} theme (L2-393)`, async ({
      tagField,
    }) => {
      await tagField.view(size, appearance);
      await tagField.open('/restaurants/1');
      const { tags } = tagField;
      await tags.type('A long tag that takes most of the sixty characters allowed');
      await tags.key('Enter');
      await tags.key('ArrowDown');
      await expect(tags.options.first()).toBeVisible();
      await tagField.fits();
      await tags.focusRemover('Hidden gem');
      await expect(tags.remover('Hidden gem')).toHaveCSS('outline-style', 'solid');
    });
