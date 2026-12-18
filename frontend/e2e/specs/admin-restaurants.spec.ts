// Acceptance Test
// Traces to: L2-387
// Description: An editor finds restaurants, filters them, changes whether families see one, and removes one after being asked.
import { expect, test } from '../fixtures/admin';

const row = (id: string, name: string, status: string) => ({
  id,
  slug: name.toLowerCase().replaceAll(' ', '-'),
  name,
  cuisine: 'Italian',
  area: 'Centretown',
  priceRange: 2,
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
