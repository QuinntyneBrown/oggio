// Acceptance Test
// Traces to: L2-412, L2-413, L2-143, L2-144
// Description: An admin fills a carousel on Today from tags or from a query, and chooses whether it shows events, films and restaurants.
import type { CarouselDetail, CarouselDraft } from '../../projects/admin/src/app/carousels-api';
import { expect, test } from '../fixtures/admin';
import { appearances, expectReflow } from '../fixtures/reflow';

const chooseTags = 'Choose 1 to 10 tags.';
const chooseShows = 'Choose at least one of events, films and restaurants.';

const restaurant = (id: string, name: string) => ({
  id,
  slug: name.toLowerCase().replaceAll(' ', '-'),
  name,
  cuisine: 'Thai',
  area: 'Centretown',
  priceRange: 2,
  status: 'published',
  updatedAt: '2026-12-18T09:00:00Z',
});

test.beforeEach(({ api }) => {
  api.restaurants = [restaurant('1', 'Pasta Corner'), restaurant('2', 'Bangkok Table')];
  api.tags = {
    'event/seashore': ['Date Night', 'Live music'],
    'event/print': ['Date Night'],
    'event/lanterns': ['Live music'],
    'film/4': ['Date Night'],
    'restaurant/1': ['Date Night'],
    'restaurant/2': ['Date Night', 'Rainy day', 'Été'],
  };
});

/** A saved carousel of the kind, as the server would hold it. */
function saved(
  api: { drafts: CarouselDetail[] },
  title: string,
  draft: Pick<CarouselDraft, 'kind'> & Partial<CarouselDraft>,
) {
  const detail: CarouselDetail = {
    id: crypto.randomUUID(),
    slug: 'local',
    status: 'draft',
    draft: {
      size: 'standard',
      title,
      note: '',
      showFrom: null,
      showUntil: null,
      rule: null,
      signal: null,
      eventIds: [],
      version: 1,
      topUp: null,
      ...draft,
    },
    events: [],
    history: [{ summary: 'Tags, Show', actor: 'Priya Shah', at: new Date().toISOString() }],
    waiting: [],
    addedByAi: {},
  };
  api.drafts.push(detail);
  return detail;
}

test('both kinds are offered, whether or not Collections is on', async ({
  api,
  shell,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await expect(carousels.kinds).toHaveCount(5);
  await expect(carousels.option('From tags')).toBeVisible();
  await expect(carousels.main).toContainText('Fills itself with what carries the tags you choose');
  await expect(carousels.main).toContainText('Fills itself with what a query finds');
  api.session.collections = true;
  await shell.open('/carousels/new');
  await expect(carousels.kinds).toHaveCount(6);
});

test('fills a carousel from tags and saves only what that kind holds', async ({
  api,
  shell,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await carousels.choose('From tags');
  await carousels.rename('Date night');
  await expect(carousels.preview).toContainText('Choose a tag to see the carousel.');
  await expect(carousels.tagSource).toContainText('0 of 10');
  for (const name of ['Events', 'Films', 'Restaurants'])
    await expect(carousels.showBox(name)).toBeChecked();
  await expect(carousels.limit).toHaveValue('20');
  await expect(carousels.main).toContainText('Counts events, films and restaurants together.');

  // Nothing chosen and nothing to show is refused, and nothing is sent.
  for (const name of ['Events', 'Films', 'Restaurants']) await carousels.show(name, false);
  await carousels.saveNew();
  await expect(carousels.summary).toBeFocused();
  await expect(carousels.summary).toContainText(chooseTags);
  await expect(carousels.summary).toContainText(chooseShows);
  await carousels.openProblem(chooseTags);
  await expect(carousels.addTag).toBeFocused();
  await carousels.openProblem(chooseShows);
  await expect(carousels.showBox('Events')).toBeFocused();
  expect(api.requests).not.toContain('POST /api/admin/carousels');
  for (const name of ['Events', 'Films', 'Restaurants']) await carousels.show(name, true);

  // Tags in use are offered with how many items carry them, found by what is typed.
  await expect(carousels.offer('Date Night')).toContainText('5 items');
  await expect(carousels.offer('Rainy day')).toContainText('1 item');
  await carousels.findTag('ete');
  await expect(carousels.offers).toHaveCount(1);
  await expect(carousels.offer('Été')).toBeVisible();
  await carousels.findTag('');
  await carousels.addTagNamed('Date Night');
  await expect(carousels.addTag).toBeFocused();
  await expect(carousels.match).toHaveCount(0);
  await carousels.addTagNamed('Live music');
  await expect(carousels.chosenTags).toHaveText(['Date Night', 'Live music']);
  await expect(carousels.tagSource).toContainText('2 of 10');
  await expect(carousels.offer('Date Night')).toHaveCount(0);
  await expect(carousels.option('Any of them')).toBeChecked();
  await expect(carousels.main).toContainText('Carries at least one of the tags');
  await expect(carousels.main).toContainText('Carries every tag');

  await carousels.removeTag('Date Night');
  await expect(carousels.button('Remove Live music')).toBeFocused();
  await expect(carousels.match).toHaveCount(0);
  await carousels.removeTag('Live music');
  await expect(carousels.addTag).toBeFocused();
  await carousels.addTagNamed('Date Night');

  // The preview mixes events, films and restaurants in turn.
  await expect(carousels.preview).toContainText(
    '2 events, 1 film and 2 restaurants carry these tags.',
  );
  await expect(carousels.previewCards).toHaveCount(5);
  await expect(carousels.previewCards.nth(1)).toContainText('Film');
  await expect(carousels.previewCards.nth(1)).toContainText('Fox');
  await expect(carousels.previewCards.nth(2)).toContainText('Restaurant');
  await expect(carousels.order).toContainText('5 of 20 · from tags');
  await expect(carousels.order).toContainText(
    'One of each in turn: an event, a film, a restaurant.',
  );
  await expect(carousels.orderRows).toHaveCount(5);
  await expect(carousels.orderRows.first()).toContainText('Seashore safari');
  await expect(carousels.orderRows.first()).toContainText('Event');
  await expect(carousels.orderRows.nth(1)).toContainText('Film');
  await expect(carousels.orderRows.nth(2)).toContainText('Pasta Corner');
  await expect(carousels.orderRows.nth(2)).toContainText('Restaurant');

  await carousels.show('Films', false);
  await carousels.showUpTo(12);
  await carousels.saveNew();
  await carousels.expectSavedUrl();
  await expect(carousels.kinds).toHaveCount(0);
  await expect(carousels.kind).toContainText('From tags');
  const body = api.drafts[0].draft;
  expect(body).toMatchObject({
    kind: 'tags',
    tags: ['Date Night'],
    match: 'any',
    shows: ['events', 'restaurants'],
    limit: 12,
    eventIds: [],
    topUp: null,
  });
  for (const foreign of ['query', 'collections', 'combine'])
    expect(body).not.toHaveProperty(foreign);

  await shell.navigate('Carousels');
  await expect(carousels.firstRow).toContainText('From tags');
  await expect(carousels.firstRow).toContainText('Tags: Date Night');
});

test('a tag nothing carries any more reads as not in use', async ({ api, shell, carousels }) => {
  const kept = saved(api, 'Rainy days', {
    kind: 'tags',
    tags: ['Date Night', 'Old favourite'],
    match: 'all',
    shows: ['events', 'films', 'restaurants'],
    limit: 20,
  });
  saved(api, 'Gone quiet', {
    kind: 'tags',
    tags: ['Old favourite'],
    match: 'any',
    shows: ['events'],
    limit: 20,
  });
  saved(api, 'Many tags', {
    kind: 'tags',
    tags: ['Date Night', 'Live music', 'Rainy day', 'Été'],
    match: 'any',
    shows: ['events'],
    limit: 20,
  });
  await shell.open('/carousels/' + kept.id);
  await expect(carousels.chosenTags).toHaveText(['Date Night', 'Old favourite · not in use']);
  await expect(carousels.option('All of them')).toBeChecked();
  await expect(carousels.history.first()).toContainText('changed the tags and what it shows');
  await shell.navigate('Carousels');
  await expect(carousels.row('Rainy days')).toContainText('Tags: Date Night, Old favourite');
  await expect(carousels.row('Gone quiet')).toContainText('Needs a tag');
  await expect(carousels.row('Many tags')).toContainText('Tags: Date Night, Live music +2');
});

test('fills a carousel from a query, and a mistake blocks it', async ({
  api,
  shell,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await carousels.choose('From a query');
  await carousels.rename('Evenings out');
  await expect(carousels.main).toContainText(
    'Same language as the event picker. For example: city IN ("Toronto", "Mississauga") AND startTime >= 17:00 AND tag IN ("Date Night")',
  );
  await expect(carousels.showBox('Events')).toBeChecked();
  await expect(carousels.showBox('Films')).not.toBeChecked();
  await expect(carousels.showBox('Restaurants')).not.toBeChecked();
  await expect(carousels.preview).toContainText('Enter a query to see the carousel.');

  await carousels.saveNew();
  await expect(carousels.summary).toContainText('Enter a query.');
  await carousels.openProblem('Enter a query.');
  await expect(carousels.query).toBeFocused();

  await carousels.writeQuery('titel = "Fox"');
  await expect(carousels.queryAlert).toContainText('(column 1)');
  await expect(carousels.preview).toContainText('Fix the query to see the carousel.');
  await carousels.saveNew();
  await expect(carousels.summary).toContainText('(column 1)');
  expect(api.requests).not.toContain('POST /api/admin/carousels');

  await carousels.writeQuery('startTime >= 17:00');
  await expect(carousels.queryAlert).toHaveCount(0);
  await expect(carousels.preview).toContainText('4 events match.');
  await expect(carousels.order).toContainText('4 of 20 · from a query');
  await carousels.saveNew();
  await carousels.expectSavedUrl();
  const body = api.drafts[0].draft;
  expect(body).toMatchObject({
    kind: 'query',
    query: 'startTime >= 17:00',
    shows: ['events'],
    limit: 20,
  });
  for (const foreign of ['tags', 'match', 'collections', 'combine'])
    expect(body).not.toHaveProperty(foreign);
  await shell.navigate('Carousels');
  await expect(carousels.firstRow).toContainText('From a query');
  await expect(carousels.firstRow).toContainText('Query');
  await expect(carousels.firstRow).not.toContainText('startTime');
});

for (const appearance of [appearances[0], appearances[2]]) {
  test(`from tags at 320 px in ${appearance.name}`, async ({ shell, carousels }) => {
    await shell.view({ width: 320, height: 640 }, appearance);
    await shell.open('/carousels/new');
    await carousels.choose('From tags');
    await carousels.addTagNamed('Date Night');
    await carousels.addTagNamed('Live music');
    await expect(carousels.orderRows.first()).toBeVisible();
    await expectReflow(carousels, 'Tags', {
      remove: carousels.button('Remove Date Night'),
      add: carousels.addTag,
      offer: carousels.offer('Rainy day'),
      show: carousels.showBox('Films'),
      limit: carousels.limit,
    });
    await carousels.checkAccessibility();
  });
}
