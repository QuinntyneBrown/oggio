// Acceptance Test
// Traces to: L2-384
// Description: Anyone opens the Collections page: published collections newest first, their counts, and its loading, empty and error states.
import { expect, test } from '../fixtures/app';
import { photo } from '../fixtures/event';

const tile = (slug: string, name: string, extra: object = {}) => ({
  slug,
  name,
  tagline: name + ' tagline',
  hero: { images: [{ src: photo, width: 1280 }], alt: name + ' hero', focus: 'middle' },
  events: 18,
  restaurants: 0,
  updatedOn: '2026-06-13',
  ...extra,
});

test.describe('a visitor', () => {
  test('sees every published collection, newest first, with its counts (L2-384)', async ({
    api,
    page,
  }) => {
    void api;
    await page.route('**/api/collections', (route) =>
      route.fulfill({
        json: {
          collections: [
            tile('summer', 'Summer by the Water', { restaurants: 3, following: 12 }),
            tile('rainy', 'Rainy Day Rescues', { events: 1, restaurants: 1 }),
          ],
        },
      }),
    );
    await page.goto('/collections');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Collections');
    await expect(
      page.getByRole('navigation', { name: 'Site' }).getByRole('link', { name: 'Places to eat' }),
    ).toHaveAttribute('href', '/restaurants');
    const cards = page.getByRole('main').getByRole('listitem');
    await expect(cards).toHaveCount(2);
    await expect(cards.first()).toContainText('Summer by the Water');
    await expect(cards.first()).toContainText('18 events · 3 places to eat · 12 following');
    await expect(cards.last()).toContainText('1 event · 1 place to eat');
    await expect(cards.last()).not.toContainText('following');
    await expect(cards.last().getByRole('link')).toHaveAttribute('href', '/c/rainy');
  });

  test('is told when there are none (L2-384)', async ({ api, page }) => {
    void api;
    await page.route('**/api/collections', (route) => route.fulfill({ json: { collections: [] } }));
    await page.goto('/collections');
    await expect(page.getByRole('heading', { name: 'No collections yet' })).toBeVisible();
  });
});

test.describe('a visitor when the list cannot be read', () => {
  test.use({ mocked: false });
  test('is told so (L2-384)', async ({ page }) => {
    await page.route('**/api/collections', (route) => route.fulfill({ status: 500, body: '' }));
    await page.goto('/collections');
    await expect(page.getByRole('alert')).toContainText('Couldn’t load collections.');
  });
});
