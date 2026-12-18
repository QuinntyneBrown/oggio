// Acceptance Test
// Traces to: L2-385
// Description: Anyone opens Places to eat: published restaurants with their status, a count, filters kept in the address, and its empty state.
import { expect, test } from '../fixtures/app';

const place = (slug: string, name: string, extra: object = {}) => ({
  slug,
  name,
  cuisine: 'Italian',
  summary: 'Somewhere to eat.',
  area: 'Centretown',
  priceRange: 2,
  openNow: true,
  ...extra,
});

test.describe('a visitor', () => {
  test('sees places to eat with their status and a count (L2-385)', async ({ api, page }) => {
    void api;
    await page.route('**/api/restaurants?*', (route) =>
      route.fulfill({
        json: {
          restaurants: [
            place('pasta-corner', 'Pasta Corner', { note: 'until 15:00' }),
            place('bangkok-table', 'Bangkok Table', {
              cuisine: 'Thai',
              openNow: false,
              note: 'Opens today at 11:30',
              cover: {
                src: 'data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7',
                alt: 'A table set for a family',
                illustration: true,
              },
              priceRange: 1,
            }),
          ],
        },
      }),
    );
    await page.goto('/restaurants');
    await expect(page).toHaveTitle('Places to eat · Oggio');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Places to eat');
    await expect(
      page.getByRole('navigation', { name: 'Site' }).getByRole('link', { name: 'Collections' }),
    ).toHaveAttribute('href', '/collections');
    await expect(page.getByText('2 places match')).toBeVisible();
    const cards = page.getByRole('main').getByRole('listitem');
    await expect(cards.first()).toContainText('Open now · until 15:00');
    await expect(cards.first()).toContainText('Italian · $$ · Centretown');
    await expect(cards.last()).toContainText('Opens today at 11:30');
    await expect(cards.last()).toContainText('Illustration');
    await expect(cards.first()).not.toContainText('Illustration');
    await expect(cards.first().getByRole('link')).toHaveAttribute('href', '/r/pasta-corner');
  });

  test('narrows by family details, kept in the address (L2-385)', async ({ api, page }) => {
    void api;
    const asked: string[] = [];
    await page.route('**/api/restaurants?*', (route) => {
      asked.push(new URL(route.request().url()).search);
      return route.fulfill({ json: { restaurants: [] } });
    });
    await page.goto('/restaurants');
    await page.getByRole('checkbox', { name: 'High chairs' }).check();
    await page.getByRole('checkbox', { name: 'Patio' }).check();
    await expect(page).toHaveURL(/family=highChairs,patio/);
    await expect.poll(() => asked.at(-1)).toContain('family=highChairs%2Cpatio');
    await page.getByRole('checkbox', { name: 'High chairs' }).uncheck();
    await expect(page).toHaveURL(/family=patio$/);
    await page.goto('/restaurants?family=playArea');
    await expect(page.getByRole('checkbox', { name: 'Play area' })).toBeChecked();
  });

  test('keeps filters in the address and asks the list for them (L2-385)', async ({
    api,
    page,
  }) => {
    void api;
    const asked: string[] = [];
    await page.route('**/api/restaurants?*', (route) => {
      asked.push(new URL(route.request().url()).search);
      return route.fulfill({ json: { restaurants: [] } });
    });
    await page.goto('/restaurants?cuisine=Thai&openNow=true');
    await expect(page.getByRole('heading', { name: 'Nothing matches all of those' })).toBeVisible();
    expect(asked.at(-1)).toBe('?cuisine=Thai&openNow=true');
    await page.getByRole('button', { name: 'Clear filters' }).click();
    await expect(page).toHaveURL(/\/restaurants$/);
    await expect(page.getByRole('heading', { name: 'No places to eat yet' })).toBeVisible();
  });
});

test('shows placeholders while the places load, then the list (L2-385)', async ({ api, page }) => {
  void api;
  let release = () => {};
  const gate = new Promise<void>((resolve) => (release = resolve));
  await page.route('**/api/restaurants?*', async (route) => {
    await gate;
    await route.fulfill({ json: { restaurants: [place('pasta-corner', 'Pasta Corner')] } });
  });
  await page.goto('/restaurants');
  await expect(
    page.getByRole('status').filter({ hasText: 'Loading places to eat' }),
  ).toBeAttached();
  await expect(page.locator('og-skeleton')).toHaveCount(6);
  release();
  await expect(page.getByText('Pasta Corner').first()).toBeVisible();
  await expect(page.locator('og-skeleton')).toHaveCount(0);
});
