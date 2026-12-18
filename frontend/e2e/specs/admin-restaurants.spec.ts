// Acceptance Test
// Traces to: L2-387, L2-388
// Description: An editor finds restaurants, filters them, changes whether families see one, and removes one after being asked.
import { expect, test } from '../fixtures/admin';

const row = (id: string, name: string, status: string) => ({
  id,
  slug: name.toLowerCase().replaceAll(' ', '-'),
  name,
  cuisine: 'Italian',
  area: 'Centretown',
  priceRange: 2,
  address: '1 Main St',
  status,
  updatedAt: '2026-12-18T09:00:00Z',
});

test.beforeEach(({ api }) => {
  api.restaurants = [
    row('1', 'Pasta Corner', 'published'),
    row('2', 'Bangkok Table', 'draft'),
    row('3', 'Canal Cafe', 'closed'),
  ];
});

test('lists restaurants with their status, and filters and finds them (L2-387)', async ({
  restaurants,
}) => {
  await restaurants.open('/restaurants');
  await expect(restaurants.title).toHaveText('Restaurants');
  await expect(restaurants.facts).toHaveText('3 restaurants · 2 not shown to families');
  await expect(restaurants.rows).toHaveCount(3);
  await expect(restaurants.rows.first()).toContainText('Pasta Corner');
  await expect(restaurants.rows.first()).toContainText('Italian · Centretown · $$ · Published');
  await expect(restaurants.rows.first()).toContainText(' · Changed ');
  await restaurants.show('Drafts');
  await expect(restaurants.rows).toHaveText([/Bangkok Table/]);
  await restaurants.show('All');
  await restaurants.find('canal');
  await expect(restaurants.rows).toHaveText([/Canal Cafe/]);
});

test('publishes, unpublishes and closes (L2-387)', async ({ api, restaurants }) => {
  await restaurants.open('/restaurants');
  await restaurants.act('Bangkok Table', 'Publish');
  await expect.poll(() => api.restaurants[1].status).toBe('published');
  await restaurants.act('Pasta Corner', 'Mark closed');
  await expect.poll(() => api.restaurants[0].status).toBe('closed');
});

test('asks before removing, and removes only on Remove restaurant (L2-387)', async ({
  api,
  restaurants,
}) => {
  await restaurants.open('/restaurants');
  await restaurants.act('Pasta Corner', 'Remove…');
  await expect(restaurants.asking('Remove Pasta Corner?')).toContainText('This can’t be undone.');
  await restaurants.answer('Cancel');
  expect(api.restaurants).toHaveLength(3);
  await restaurants.act('Pasta Corner', 'Remove…');
  await restaurants.answer('Remove restaurant');
  await expect
    .poll(() => api.restaurants.map((item) => item.name))
    .toEqual(['Bangkok Table', 'Canal Cafe']);
});

test('says so when there are none (L2-387)', async ({ api, restaurants }) => {
  api.restaurants = [];
  await restaurants.open('/restaurants');
  await expect(restaurants.noneYet).toBeVisible();
});

test('adds a restaurant: refuses to publish what is missing, then saves a draft (L2-388)', async ({
  api,
  restaurants,
}) => {
  await restaurants.open('/restaurants');
  await restaurants.openAdd();
  await expect(restaurants.title).toHaveText('Add restaurant');
  await expect(restaurants.toFinish).toContainText('6 things to finish');
  await restaurants.enter('Name', 'Garden Table');
  await restaurants.enter('Cuisine', 'Brunch');
  await expect(restaurants.toFinish).toContainText('4 things to finish');
  await restaurants.tick('Kids’ menu');
  await restaurants.choose('Publish');
  await expect(restaurants.alert).toContainText('Add the address.');
  expect(api.restaurants.filter((item) => item.name === 'Garden Table')).toHaveLength(1);
  await restaurants.enter('Address', '1 Main St');
  await expect(restaurants.toFinish).toContainText('3 things to finish');
  await restaurants.choose('Save draft');
  await expect(restaurants.status).toContainText('Draft saved. Only admins can see it.');
  // The first save made it, so the second changed it and added no other.
  expect(api.restaurants.filter((item) => item.name === 'Garden Table')).toHaveLength(1);
  expect(api.restaurantSent.at(-1)).toMatchObject({
    address: '1 Main St',
    familyDetails: ['kidsMenu'],
  });
});

test('edits a restaurant and keeps what the form does not show (L2-388)', async ({
  api,
  restaurants,
}) => {
  await restaurants.open('/restaurants');
  await restaurants.openRow('Pasta Corner');
  await expect(restaurants.title).toHaveText('Edit restaurant');
  await expect(restaurants.field('Name')).toHaveValue('Pasta Corner');
  await restaurants.enter('Cuisine', 'Pizza');
  await restaurants.choose('Save changes');
  await expect(restaurants.status).toContainText('Pasta Corner is live.');
  await expect(restaurants.viewLive).toHaveAttribute('href', 'https://oggio.ca/r/pasta-corner');
  expect(api.restaurantSent.at(-1)).toMatchObject({
    cuisine: 'Pizza',
    hours: [{ weekday: 1, opens: '11:30', closes: '21:00' }],
  });
});

test('shows the week and saves a closed day and a split day (L2-388)', async ({
  api,
  restaurants,
}) => {
  await restaurants.open('/restaurants');
  await restaurants.openRow('Pasta Corner');
  await expect(restaurants.hours('Monday', 1, 'opens')).toHaveValue('11:30');
  await expect(restaurants.hours('Sunday', 1, 'opens')).toHaveValue('');
  // Monday is closed, and Tuesday is open for lunch and dinner.
  await restaurants.setHours('Monday', 1, '', '');
  await restaurants.setHours('Tuesday', 1, '11:30', '14:00');
  await restaurants.setHours('Tuesday', 2, '17:00', '21:00');
  await restaurants.choose('Save changes');
  await expect(restaurants.status).toContainText('Pasta Corner is live.');
  expect(api.restaurantSent.at(-1)).toMatchObject({
    hours: [
      { weekday: 2, opens: '11:30', closes: '14:00' },
      { weekday: 2, opens: '17:00', closes: '21:00' },
    ],
  });
});

test('turns restaurants in feeds on, sets how many, and off again (L2-389)', async ({
  api,
  restaurants,
}) => {
  await restaurants.open('/restaurants');
  await restaurants.chooseFeed('3');
  await expect(restaurants.feedNotice).toHaveText('Feeds show up to 3 restaurants.');
  expect(api.restaurantFeed).toEqual([3]);
  await restaurants.chooseFeed('0');
  await expect(restaurants.feedNotice).toHaveText('Restaurants are off in feeds.');
  expect(api.restaurantFeed).toEqual([3, 0]);
});

test('filters by area and cuisine, keeps the choices in the address, and restores them (L2-387)', async ({
  api,
  restaurants,
}) => {
  api.restaurants = [
    row('1', 'Pasta Corner', 'published'),
    { ...row('2', 'Bangkok Table', 'published'), cuisine: 'Thai', area: 'Westboro' },
    { ...row('3', 'Canal Cafe', 'draft'), cuisine: 'Thai', area: 'Centretown' },
  ];
  await restaurants.open('/restaurants');
  await restaurants.cuisineChoice.selectOption('Thai');
  await expect(restaurants.rows).toHaveCount(2);
  await restaurants.areaChoice.selectOption('Westboro');
  await expect(restaurants.rows).toHaveText([/Bangkok Table/]);
  await expect.poll(() => restaurants.address()).toContain('area=Westboro');
  expect(restaurants.address()).toContain('cuisine=Thai');
  await restaurants.open('/restaurants?cuisine=Thai&status=draft');
  await expect(restaurants.rows).toHaveText([/Canal Cafe/]);
  await expect(restaurants.cuisineChoice).toHaveValue('Thai');
});

test('says which restaurants have no photo and filters to them, kept in the address (L2-387)', async ({
  api,
  restaurants,
}) => {
  api.restaurants = [
    { ...row('1', 'Pasta Corner', 'published'), photos: 2, cover: '/api/admin/photos/g1' },
    { ...row('2', 'Bangkok Table', 'draft'), photos: 0 },
  ];
  await restaurants.open('/restaurants');
  await expect(restaurants.row('Bangkok Table')).toContainText('No photo');
  await expect(restaurants.row('Pasta Corner')).not.toContainText('No photo');
  await expect(restaurants.coverOf('Pasta Corner')).toHaveAttribute('src', '/api/admin/photos/g1');
  await expect(restaurants.coverOf('Bangkok Table')).toHaveCount(0);
  await restaurants.tickMissingPhoto();
  await expect(restaurants.rows).toHaveText([/Bangkok Table/]);
  await expect.poll(() => restaurants.address()).toContain('photo=missing');
  await restaurants.open('/restaurants?photo=missing');
  await expect(restaurants.missingPhoto).toBeChecked();
  await expect(restaurants.rows).toHaveText([/Bangkok Table/]);
});

test('says when a name at an address is already listed, links to it, and lets the admin carry on (L2-388)', async ({
  api,
  restaurants,
}) => {
  await restaurants.open('/restaurants/new');
  await restaurants.enter('Name', 'pasta corner');
  await restaurants.enter('Address', '1 Main St');
  await expect(restaurants.alreadyListed).toContainText(
    'Pasta Corner at 1 Main St is already listed',
  );
  await expect(restaurants.openIt).toHaveAttribute('href', '/restaurants/1');
  await restaurants.enter('Address', '2 Side St');
  await expect(restaurants.alreadyListed).toHaveCount(0);
  await restaurants.enter('Cuisine', 'Italian');
  await restaurants.choose('Save draft');
  await expect
    .poll(() => api.restaurants.filter((item) => item.name === 'pasta corner').length)
    .toBe(1);
});

test('previews the family listing as the form is filled (L2-388 criterion 2)', async ({
  restaurants,
}) => {
  await restaurants.open('/restaurants/new');
  await expect(restaurants.preview).toContainText('Closed now · Cuisine · Area');
  await restaurants.enter('Name', 'Garden Table');
  await restaurants.enter('Cuisine', 'Brunch');
  await restaurants.enter('Area', 'The Glebe');
  await restaurants.enter('One-line summary', 'Pancakes for everyone.');
  await expect(restaurants.preview).toContainText('Garden Table');
  await expect(restaurants.preview).toContainText('Closed now · Brunch · The Glebe');
  await expect(restaurants.preview).toContainText('Pancakes for everyone.');
});

test('adds photos to a saved restaurant, describes them, chooses the cover and removes one (L2-388 criterion 4)', async ({
  api,
  restaurants,
}) => {
  await restaurants.open('/restaurants');
  await restaurants.openRow('Pasta Corner');
  await restaurants.addPhoto('front.jpg');
  await restaurants.addPhoto('patio.jpg');
  await expect(restaurants.photoNotes).toHaveCount(2);
  await expect(restaurants.photoNotes.first()).toContainText('Cover');
  await restaurants.describePhoto(1, 'The front window');
  await expect
    .poll(() => api.photoChanges.at(-1))
    .toEqual({ id: 'p1', change: { alt: 'The front window' } });
  await restaurants.choose('Make photo 2 the cover');
  await expect(restaurants.photoNotes.last()).toContainText('Cover');
  await restaurants.choose('Remove photo 1');
  await expect(restaurants.photoNotes).toHaveCount(1);
});

test('tells someone refused the list that they lack permission, with no retry (L2-387)', async ({
  api,
  restaurants,
}) => {
  await api.failNext('restaurants', 403);
  await restaurants.open('/restaurants');
  await expect(restaurants.noPermission).toBeVisible();
  await expect(restaurants.rows).toHaveCount(0);
});

test('generates a photo from a prompt the form starts and adds it as an Illustration (L2-388 criterion 4)', async ({
  api,
  restaurants,
}) => {
  api.session.imageGeneration = true;
  await restaurants.open('/restaurants');
  await restaurants.openRow('Pasta Corner');
  await restaurants.openGenerator();
  await expect(restaurants.generate.prompt).toHaveValue(/Italian restaurant, Pasta Corner/);
  await restaurants.generateFrom('A window table with a high chair');
  await expect(restaurants.photoNotes).toHaveCount(1);
  await expect(restaurants.photoNotes.first()).toContainText('Illustration');
  expect(api.generations.at(-1)).toMatchObject({ prompt: 'A window table with a high chair' });
});

test('offers no photo generation where the server has no key (L2-388 criterion 4)', async ({
  api,
  restaurants,
}) => {
  api.session.imageGeneration = false;
  await restaurants.open('/restaurants');
  await restaurants.openRow('Pasta Corner');
  await expect(restaurants.photoInput).toBeVisible();
  await expect(restaurants.generatePhoto).toBeHidden();
});
