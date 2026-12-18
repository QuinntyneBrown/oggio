// Acceptance Test
// Traces to: L2-394
// Description: Staff narrow the Events list, the Restaurants list and the films of Film feed by tags: must-have tags, all or any of them, and tags to leave out, kept in the address.
import { expect, test } from '../fixtures/admin-films';
import { appearances } from '../fixtures/reflow';

const row = (id: string, name: string) => ({
  id,
  slug: name.toLowerCase().replaceAll(' ', '-'),
  name,
  cuisine: 'Italian',
  area: 'Centretown',
  priceRange: 2,
  address: '1 Main St',
  status: 'published',
  updatedAt: '2026-12-18T09:00:00Z',
});

test.beforeEach(({ api }) => {
  api.restaurants = [
    row('1', 'Pasta Corner'),
    row('2', 'Bangkok Table'),
    row('3', 'Canal Cafe'),
    row('4', 'Dumpling Den'),
  ];
  api.tags = {
    'restaurant/1': ['Date Night', '18+', 'Expensive', 'Hidden gem', 'Rainy day'],
    'restaurant/2': ['Date Night', 'Hidden gem'],
    'restaurant/3': ['18+'],
  };
});

test('shows each restaurant’s tags and narrows the list by them (L2-394)', async ({
  tagFilter,
}) => {
  await tagFilter.open('/restaurants');
  const { tags, restaurants } = tagFilter;
  // Up to three tags show, and "+2" stands for the rest, named in its title.
  await expect(tagFilter.shown(restaurants.first())).toHaveText(/^Date Night18\+Expensive\+2/);
  await expect(tagFilter.more(restaurants.first())).toHaveAttribute(
    'title',
    'Hidden gem, Rainy day',
  );
  await expect(tagFilter.shown(restaurants.nth(3))).toHaveText('');
  // The tags in use on this list, most used first, each with how many rows carry it.
  await expect(tags.inUse).toHaveText([
    '18+2',
    'Date Night2',
    'Hidden gem2',
    'Expensive1',
    'Rainy day1',
  ]);

  await tags.need('Date Night');
  await expect(restaurants).toHaveCount(2);
  // One must-have tag needs no choice of how to match.
  await expect(tags.match).toHaveCount(0);
  await tags.need('18+');
  await expect(tags.way('All of them')).toBeChecked();
  await expect(restaurants).toHaveText([/Pasta Corner/]);
  await expect(tags.chosen).toHaveText(['Date Night', 'and18+']);
  await expect.poll(() => tagFilter.address()).toBe('?tags=Date Night,18+');

  await tags.choose('Any of them');
  await expect(restaurants).toHaveText([/Pasta Corner/, /Bangkok Table/, /Canal Cafe/]);
  await expect(tags.chosen).toHaveText(['Date Night', 'or18+']);
  await expect.poll(() => tagFilter.address()).toBe('?tags=Date Night,18+&match=any');

  // A tag to leave out hides its rows whatever Match says.
  await tags.leaveOut('Expensive');
  await expect(restaurants).toHaveText([/Bangkok Table/, /Canal Cafe/]);
  await expect(tags.chosen).toHaveText(['Date Night', 'or18+', 'notExpensive']);
  await expect
    .poll(() => tagFilter.address())
    .toBe('?tags=Date Night,18+&notTags=Expensive&match=any');

  // The address restores the filter.
  await tagFilter.reload();
  await expect(restaurants).toHaveText([/Bangkok Table/, /Canal Cafe/]);
  await expect(tags.way('Any of them')).toBeChecked();

  await tags.remove('18+');
  await expect(restaurants).toHaveText([/Bangkok Table/]);
  await tags.clear();
  await expect(restaurants).toHaveCount(4);
  await expect.poll(() => tagFilter.address()).toBe('');
});

test('finds a tag among many, and says when tags leave no restaurants (L2-394)', async ({
  api,
  tagFilter,
}) => {
  api.tags['restaurant/4'] = ['Birthday-worthy', 'New and exciting', 'Toddler-friendly'];
  // A tag in the address that no row carries shows as a chip and finds nothing.
  await tagFilter.open('/restaurants?tags=Nobody has this');
  const { tags, restaurants } = tagFilter;
  await expect(tags.chosen).toHaveText(['Nobody has this']);
  await expect(restaurants).toHaveCount(0);
  await expect(tagFilter.said.filter({ hasText: 'No restaurants match.' })).toBeVisible();
  await tagFilter.clearFilters();
  await expect(restaurants).toHaveCount(4);

  // Six show until "Show all" is chosen.
  await expect(tags.inUse).toHaveCount(6);
  await tags.showAll();
  await expect(tags.inUse).toHaveCount(8);
  await tags.find('DAY');
  await expect(tags.inUse).toHaveText(['Birthday-worthy1', 'Rainy day1']);
  await tags.find('zzz');
  await expect(tags.none).toBeVisible();
});

test('writes a tag filter on Events into the query (L2-394)', async ({ api, tagFilter }) => {
  const [first, second, third] = api.data.events;
  Object.assign(api.data, {
    today: '2026-06-13',
    activities: [],
    facts: Object.fromEntries(
      api.data.events.map(({ id }) => [id, { activity: [], startTime: '10:00', price: 0 }]),
    ),
  });
  api.tags = {
    ['event/' + first.id]: ['Rainy day', '18+'],
    ['event/' + second.id]: ['Rainy day'],
    ['event/' + third.id]: ['18+'],
  };
  await tagFilter.open('/events');
  const { tags, events } = tagFilter;
  await expect(tagFilter.shown(events.first())).toHaveText('Rainy day18+');
  await tagFilter.showFilters();
  await expect(tags.inUse).toHaveText(['18+2', 'Rainy day2']);
  await tags.need('Rainy day');
  await tags.need('18+');
  await expect(events).toHaveCount(1);
  await expect.poll(() => tagFilter.address()).toContain('query=tag = "Rainy day" AND tag = "18+"');
  await expect.poll(() => tagFilter.address()).toContain('tags=Rainy day,18+');
  await tags.choose('Any of them');
  await expect(events).toHaveCount(3);

  // Query shows the same conditions, and a query typed there shows in Filters.
  await tagFilter.showQuery();
  await expect(tagFilter.query).toHaveValue(/^tag IN \("Rainy day", "18\+"\)/);
});

test('opens Events from an address that names tags alone (L2-394)', async ({ api, tagFilter }) => {
  const [first, second] = api.data.events;
  Object.assign(api.data, {
    today: '2026-06-13',
    activities: [],
    facts: Object.fromEntries(
      api.data.events.map(({ id }) => [id, { activity: [], startTime: '10:00', price: 0 }]),
    ),
  });
  api.tags = { ['event/' + first.id]: ['Rainy day'], ['event/' + second.id]: ['Rainy day', '18+'] };
  await tagFilter.open('/events?tags=Rainy day&notTags=18%2B');
  await expect(tagFilter.events).toHaveCount(1);
  await expect
    .poll(() => tagFilter.address())
    .toContain('query=tag = "Rainy day" AND NOT tag IN ("18+")');
  // Tags that leave nothing read as the list's own no-results state.
  await tagFilter.open('/events?tags=Nobody has this');
  await expect(tagFilter.noEvents).toBeVisible();
  await tagFilter.clearFilters();
  await expect(tagFilter.events).toHaveCount(api.data.events.length);
});

test('narrows the films of Film feed by tags (L2-394)', async ({ films, tagFilter }) => {
  films.suffix = '3f9a';
  films.tags = { 5: ['Rainy day', 'Date Night'], 4: ['Date Night'] };
  await tagFilter.open('/jobs/films');
  const { tags } = tagFilter;
  await expect(tagFilter.films).toHaveCount(2);
  await expect(tags.inUse).toHaveText(['Date Night2', 'Rainy day1']);
  await tags.need('Rainy day');
  await expect(tagFilter.films).toHaveText([/The Kite Makers/]);
  await expect(tagFilter.filmCount).toHaveText('1 of 2 films');
  await expect.poll(() => tagFilter.address()).toBe('?tags=Rainy day');
  await tags.leaveOut('Date Night');
  await expect(tagFilter.films).toHaveCount(0);
  await expect(tagFilter.said.filter({ hasText: 'No films match these tags.' })).toBeVisible();
  await tagFilter.clearFilters();
  await expect(tagFilter.films).toHaveCount(2);
});

for (const [name, size] of [
  ['390 px', { width: 390, height: 844 }],
  ['1280 px', { width: 1280, height: 900 }],
] as const)
  for (const appearance of [appearances[0], appearances[2]])
    test(`the Tags filter fits at ${name} in the ${appearance.name} theme (L2-394)`, async ({
      tagFilter,
    }) => {
      await tagFilter.view(size, appearance);
      await tagFilter.open('/restaurants?tags=Date Night,18%2B&notTags=Expensive&match=any');
      await expect(tagFilter.tags.chosen).toHaveCount(3);
      await tagFilter.fits();
    });
