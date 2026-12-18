// Acceptance Test
// Traces to: L2-326, L2-328, L2-343
// Description: Choose the events of a collection by hand: search, add, put in order and remove, by mouse or keyboard.
import { expect, test } from '../fixtures/admin';
import { pickable, sampleCollections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
});

test('lists the events in their order, under a tab that counts them (L2-326 criterion 1, L2-328 criterion 7)', async ({
  collection,
}) => {
  await collection.openAt();
  await expect(collection.tabs).toHaveText([
    'Page',
    'Events · 3',
    'Places to eat · 0',
    'Email updates',
  ]);
  await collection.showTab(/Events/);
  await expect(collection.details).toBeHidden();
  await expect(collection.main).toContainText('3 events in this order');
  await expect(collection.titles).toHaveText([
    'Toddler soft play',
    'Baby rhyme time',
    'Parent and tot swim',
  ]);
  await expect(collection.rows.first()).toContainText(
    'Mon 15 Jun · Jack Purcell Community Centre · Play',
  );
  await expect(collection.control('Move up: Toddler soft play')).toBeDisabled();
  await expect(collection.control('Move down: Parent and tot swim')).toBeDisabled();
});

test('moves between the tabs with the arrow keys, and Tab enters the panel (L2-343 criterion 3)', async ({
  collection,
}) => {
  await collection.openAt();
  const [first, events, emails] = [0, 1, 3].map((index) => collection.tabs.nth(index));
  await first.focus();
  await collection.tapKey('ArrowRight');
  await expect(events).toBeFocused();
  await expect(events).toHaveAttribute('aria-selected', 'true');
  await collection.tapKey('End');
  await expect(emails).toBeFocused();
  await collection.tapKey('ArrowRight');
  await expect(first).toBeFocused();
  await collection.tapKey('ArrowLeft');
  await expect(emails).toBeFocused();
  await collection.tapKey('Home');
  await expect(first).toHaveAttribute('aria-selected', 'true');
  await collection.tapKey('Tab');
  await expect(collection.panel).toBeFocused();
});

test('adds an event from a search and saves the list (L2-328 criterion 6)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Events/);
  await collection.find('story');
  await expect(collection.offers).toHaveCount(3);
  await collection.add('Storytime in the garden');
  await expect(collection.offers).toHaveCount(0);
  await expect(collection.search).toHaveValue('');
  await expect(collection.search).toBeFocused();
  await expect(collection.titles.last()).toHaveText('Storytime in the garden');
  await expect(collection.tabs.nth(1)).toHaveText('Events · 4');
  await collection.find('story');
  await expect(collection.offers).toHaveCount(2);
  expect(api.collections.searches.at(-1)).toEqual({ q: 'story', except: ['e0', 'e1', 'e2', 'e4'] });

  await collection.submit();
  await expect(collection.bar).toBeHidden();
  expect(api.collections.saved[0].eventIds).toEqual(['e0', 'e1', 'e2', 'e4']);
  await expect(collection.tabs.nth(1)).toHaveText('Events · 4');
});

test('moves and removes with the keyboard, and keeps focus nearby (L2-343 criterion 4)', async ({
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Events/);
  await collection.enter('Move down: Toddler soft play');
  await expect(collection.titles.nth(1)).toHaveText('Toddler soft play');
  await expect(collection.control('Move down: Toddler soft play')).toBeFocused();
  await expect(collection.announced).toHaveText('Toddler soft play is now 2 of 3');
  await collection.enter('Move down: Toddler soft play');
  // Move down is off at the end of the list, so focus goes to Move up beside it.
  await expect(collection.control('Move up: Toddler soft play')).toBeFocused();

  await collection.pressControl('Remove Baby rhyme time');
  await expect(collection.control('Remove Parent and tot swim')).toBeFocused();
  await expect(collection.announced).toHaveText('Baby rhyme time removed');
  await collection.pressControl('Remove Toddler soft play');
  await expect(collection.control('Remove Parent and tot swim')).toBeFocused();
  await collection.pressControl('Remove Parent and tot swim');
  await expect(collection.main).toContainText('No events yet. Add some above.');
  await expect(collection.search).toBeFocused();
  await collection.discard();
  await expect(collection.rows).toHaveCount(3);
});

test('holds a hundred events and no more (L2-328 criteria 6 and 7)', async ({
  api,
  collection,
}) => {
  api.collections.opensWith = Array.from({ length: 100 }, (_, n) => ({
    ...pickable[0],
    id: 'many' + n,
    title: 'Puppet show ' + n,
  }));
  await collection.openAt();
  await collection.showTab(/Events/);
  await expect(collection.rows).toHaveCount(20);
  await expect(collection.main).toContainText('and 80 more');
  await collection.act('Show all 100');
  await expect(collection.rows).toHaveCount(100);
  await collection.find('story');
  await collection.add('Bilingual story time');
  await expect(collection.alert).toHaveText('A collection can hold 100 hand-picked events.');
  await expect(collection.rows).toHaveCount(100);
  await expect(collection.bar).toBeHidden();
});

test('says when nothing matches, and when the search fails (L2-328 criterion 6)', async ({
  api,
  collection,
}) => {
  await collection.openAt('00000000-0000-4000-8000-000000000003');
  await collection.showTab(/Events · 0/);
  await expect(collection.main).toContainText('No events yet. Add some above.');
  await collection.find('lego');
  await expect(collection.main).toContainText('No events match “lego”.');
  await api.failNext('collections/events/search');
  await collection.find('story');
  await expect(collection.alert).toContainText('Couldn’t search. Try again.');
  await collection.act('Try again');
  await expect(collection.offers).toHaveCount(3);
});

test('a refused save opens the tab with the problem (L2-330 criterion 2)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Events/);
  await collection.pressControl('Remove Baby rhyme time');
  const detail = 'One of these events can’t be shown any more. Remove it or choose another.';
  api.collections.refusals.push({ status: 400, json: { field: 'events', detail } });
  await collection.showTab(/Page/);
  await collection.submit();
  await expect(collection.alert).toHaveText(detail);
  await expect(collection.rows).toHaveCount(2);

  await collection.showTab(/Page/);
  await collection.write('name', '');
  await collection.showTab(/Events/);
  await collection.submit();
  await expect(collection.name).toBeFocused();
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`fits ${width}px in ${appearance.name} (L2-343 criteria 1, 7 and 8)`, async ({
      collection,
    }) => {
      await collection.view({ width, height: 840 }, appearance);
      await collection.openAt();
      await collection.showTab(/Events/);
      await collection.find('story');
      await expect(collection.offers).toHaveCount(3);
      await collection.fit(width);
      await collection.checkAccessibility();
      expect(await collection.smallTargets()).toEqual([]);
    });
  }
}

test('adds restaurants, puts them in order, and saves them with the draft (L2-383)', async ({
  api,
  collection,
}) => {
  const place = (id: string, name: string) => ({
    id,
    slug: id,
    name,
    cuisine: 'Italian',
    area: 'Centretown',
    priceRange: 2,
    status: 'published',
    updatedAt: '2026-12-18T09:00:00Z',
  });
  api.restaurants = [place('r1', 'Pasta Corner'), place('r2', 'Bangkok Table')];
  api.collections.restaurantNames.set('r1', {
    id: 'r1',
    slug: 'r1',
    name: 'Pasta Corner',
    cuisine: 'Italian',
    status: 'published',
  });
  api.collections.restaurantNames.set('r2', {
    id: 'r2',
    slug: 'r2',
    name: 'Bangkok Table',
    cuisine: 'Italian',
    status: 'published',
  });
  await collection.openAt();
  await collection.showTab(/Places to eat/);
  await collection.addRestaurant('Pasta Corner');
  await collection.addRestaurant('Bangkok Table');
  await expect(collection.tabs.nth(2)).toHaveText('Places to eat · 2');
  await collection.moveRestaurantDown('Pasta Corner');
  await collection.submit();
  expect(api.collections.restaurantsSent.at(-1)).toEqual(['r2', 'r1']);
  await collection.removeRestaurant('Bangkok Table');
  await collection.submit();
  expect(api.collections.restaurantsSent.at(-1)).toEqual(['r1']);
});

test('previews the places to eat the page will show, and says how many wait for publishing (L2-383)', async ({
  api,
  collection,
}) => {
  api.collections.restaurantsHeld = [
    { id: 'r1', slug: 'r1', name: 'Pasta Corner', cuisine: 'Italian', status: 'published' },
    { id: 'r2', slug: 'r2', name: 'Bangkok Table', cuisine: 'Thai', status: 'draft' },
  ];
  await collection.openAt();
  await expect(collection.previewEat).toContainText('Places to eat · 1');
  await expect(collection.previewEat).toContainText('Pasta Corner');
  await expect(collection.previewEat).not.toContainText('Bangkok Table');
  await expect(collection.previewEat).toContainText('1 not shown until it is published');
});
