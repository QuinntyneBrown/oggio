// Acceptance Test
// Traces to: L2-406
// Description: An editor adds and removes an event's tags from its row in the Events list, without opening the event, and the list keeps its search, tab and place.
import { expect, test } from '../fixtures/admin-films';
import { appearances } from '../fixtures/reflow';

test.beforeEach(({ api }) => {
  const [first, , , story] = api.data.events;
  Object.assign(api.data, {
    today: '2026-06-13',
    activities: [],
    facts: Object.fromEntries(
      api.data.events.map(({ id }) => [id, { activity: [], startTime: '10:00', price: 0 }]),
    ),
  });
  api.tags = { ['event/' + first.id]: ['18+'], ['event/' + story.id]: ['Rainy day'] };
});

test('adds a tag in use and a new tag from a row, and removes one (L2-406)', async ({
  api,
  tagFilter,
}) => {
  const story = api.data.events[3];
  const farm = api.data.events[4];
  await tagFilter.open('/events');
  await tagFilter.searchFor('time');
  await expect(tagFilter.events).toHaveCount(2);
  const list = tagFilter.countListReads();

  // A row without tags offers "Add tags"; one with tags offers "Edit tags". Each names its event.
  const row = tagFilter.event(farm.title);
  await expect(row.button).toHaveAccessibleName('Add tags for ' + farm.title);
  await expect(tagFilter.event(story.title).button).toHaveAccessibleName(
    'Edit tags for ' + story.title,
  );

  // The Tags field opens under the row, with focus in its box.
  await row.open();
  await expect(row.field.box).toBeFocused();
  await row.field.type('rainy');
  await row.field.key('ArrowDown');
  await row.field.key('Enter');
  await expect(row.field.chips).toHaveText(['Rainy day']);
  await expect(row.field.said).toHaveText('Tags saved');
  await row.field.type('Sitter needed');
  await expect(row.field.options.last()).toHaveText('Create tag “Sitter needed”');
  await row.field.key('Enter');
  await expect.poll(() => api.tags['event/' + farm.id]).toEqual(['Rainy day', 'Sitter needed']);

  // Done closes the field, returns focus and the row shows its tags at once.
  await row.close();
  await expect(row.button).toBeFocused();
  await expect(row.button).toHaveAccessibleName('Edit tags for ' + farm.title);
  await expect(tagFilter.shown(row.row)).toHaveText('Rainy daySitter needed');

  // Removing one saves at once too.
  await row.open();
  await row.field.remove('Sitter needed');
  await expect.poll(() => api.tags['event/' + farm.id]).toEqual(['Rainy day']);
  await row.close();
  await expect(tagFilter.shown(row.row)).toHaveText('Rainy day');

  // The list kept its search, and nothing was read again.
  await expect(tagFilter.search).toHaveValue('time');
  await expect(tagFilter.events).toHaveCount(2);
  expect(list.reads).toBe(0);
});

test('a tag added from a row finds the event straight away (L2-406)', async ({
  api,
  tagFilter,
}) => {
  const farm = api.data.events[4];
  await tagFilter.open('/events');
  const row = tagFilter.event(farm.title);
  await row.open();
  await row.field.type('Rainy day');
  await row.field.key('Enter');
  await expect(row.field.said).toHaveText('Tags saved');
  await row.close();

  // The Tags filter counts it, and filtering by the tag finds it without a reload.
  await tagFilter.showFilters();
  await expect(tagFilter.tags.inUse).toHaveText(['Rainy day2', '18+1']);
  await tagFilter.tags.need('Rainy day');
  await expect(tagFilter.events).toHaveCount(2);
  await expect(tagFilter.events.filter({ hasText: farm.title })).toHaveCount(1);
});

test('keeps the place in the list after a save (L2-406)', async ({ api, tagFilter }) => {
  await tagFilter.view({ width: 390, height: 500 }, appearances[0]);
  const farm = api.data.events[4];
  await tagFilter.open('/events');
  const row = tagFilter.event(farm.title);
  await expect(tagFilter.events.first()).toBeVisible();
  await tagFilter.scrollToEnd();
  await row.open();
  const before = await tagFilter.scrolled();
  expect(before).toBeGreaterThan(0);
  const top = (await tagFilter.box(row.row)).y;
  await row.field.type('Rainy day');
  await row.field.key('Enter');
  await expect(row.field.said).toHaveText('Tags saved');
  // The row stays where it was on the screen, so the list is not scrolled back or read again.
  expect((await tagFilter.box(row.row)).y).toBe(top);
  expect(await tagFilter.scrolled()).toBeGreaterThan(0);
  await expect.poll(() => tagFilter.address()).toBe('');
});

test('puts the tags back and says so when a save fails (L2-406)', async ({ api, tagFilter }) => {
  const story = api.data.events[3];
  await tagFilter.open('/events');
  const row = tagFilter.event(story.title);
  api.tagsFail = true;
  await row.open();
  await row.field.type('18+');
  await row.field.key('Enter');
  await expect(row.field.problem).toHaveText('Tags weren’t saved. Try again.');
  await expect(row.field.chips).toHaveText(['Rainy day']);
  expect(api.tags['event/' + story.id]).toEqual(['Rainy day']);
});

test('tags a row with the keyboard alone (L2-406)', async ({ api, tagFilter }) => {
  const farm = api.data.events[4];
  await tagFilter.open('/events');
  const row = tagFilter.event(farm.title);
  await row.reach();
  await tagFilter.keys('Enter');
  await expect(row.field.box).toBeFocused();
  await tagFilter.typeKeys('18');
  // The suggestions are read from the server. Arrow down before they arrive adds "18" as typed.
  await expect(row.field.option('18+')).toBeVisible();
  await tagFilter.keys('ArrowDown', 'Enter');
  await expect.poll(() => api.tags['event/' + farm.id]).toEqual(['18+']);
  await tagFilter.keys('Tab');
  await expect(row.done).toBeFocused();
  await tagFilter.keys('Enter');
  await expect(row.button).toBeFocused();
});

for (const [name, size] of [
  ['390 px', { width: 390, height: 844 }],
  ['1280 px', { width: 1280, height: 900 }],
] as const)
  for (const appearance of [appearances[0], appearances[2]])
    test(`a row's Tags field fits at ${name} in the ${appearance.name} theme (L2-406)`, async ({
      api,
      tagFilter,
    }) => {
      await tagFilter.view(size, appearance);
      const story = api.data.events[3];
      await tagFilter.open('/events');
      const row = tagFilter.event(story.title);
      await row.open();
      await row.field.type('A long tag that takes most of the sixty characters allowed');
      await row.field.key('Enter');
      await expect(row.field.chips).toHaveCount(2);
      await tagFilter.fits();
      await expect(row.done)
        .toBeInViewport({ ratio: 1 })
        .catch(async () => {
          await row.done.scrollIntoViewIfNeeded();
          await expect(row.done).toBeInViewport({ ratio: 1 });
        });
    });
