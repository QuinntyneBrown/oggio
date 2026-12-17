// Acceptance Test
// Traces to: L2-278, L2-279
// Description: A Canadian theatrical opening can stand alone and opens an optional, explicit search.
import { test, expect } from '../fixtures/app';
import { day } from '../fixtures/day';

test.use({ complete: true });
for (const search of [true, false]) {
  test(
    'a film with showtime search ' + (search ? 'enabled' : 'disabled'),
    async ({ page, today }) => {
      const film = {
        id: 24,
        title: 'The Lighthouse Fox',
        release: '2026-07-11',
        certificate: 'PG',
        runtime: 94,
        overview: 'A fox keeps the light burning.',
        genres: 'Adventure',
        poster: '/images/charlie-brown-christmas.jpg',
      };
      await page.route('**/api/today', (route) =>
        route.fulfill({
          json: { ...day, picks: search ? [] : day.picks, films: [film], filmSearch: search },
        }),
      );
      await today.open();
      const row = page.getByRole('link', { name: /^(?!Event details).*The Lighthouse Fox/ });
      await expect(row).toContainText('Playing at theatres near you');
      await expect(row).toContainText('PG · 1h 34m');
      await expect(row).toContainText('11 July 2026');
      await expect(page.getByText('Nothing worth going out for today.')).toHaveCount(0);
      await expect(page.getByText('Splash morning', { exact: true })).toHaveCount(search ? 0 : 1);
      await row.press('Enter');
      await expect(page.getByRole('heading', { name: film.title })).toBeVisible();
      await expect(page.getByText(film.overview)).toBeVisible();
      const link = page.getByRole('link', { name: /Find showtimes/ });
      await expect(link).toHaveCount(search ? 1 : 0);
      if (search) {
        const near = page.getByLabel('Near (optional)');
        await expect(near).toHaveValue('');
        await near.fill('North & West');
        await expect(link).toHaveAttribute('href', /North%20%26%20West/);
      }
      for (const width of [360, 768, 1280]) {
        await page.setViewportSize({ width, height: 800 });
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      }
      expect(await today.accessibilityIssues()).toEqual([]);
      await page.getByRole('main').getByRole('link', { name: /Today/ }).click();
      await expect(row).toBeVisible();
    },
  );
}

test('reviewed releases use local artwork and link to the provincial rating', async ({
  page,
  today,
}) => {
  const film = {
    id: -33906,
    title: 'Flavia Girl Detective',
    release: '2026-12-04',
    certificate: 'PG',
    runtime: 96,
    ratingSource: 'https://www.alberta.ca/search-movie-ratings.aspx?fid=33906',
    poster: '/images/flavia.svg',
  };
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, picks: [], films: [film], filmSearch: true } }),
  );
  await today.open();
  const row = page.getByRole('link', { name: /^(?!Event details).*Flavia/ });
  await expect(row.locator('img')).toHaveJSProperty('naturalWidth', 240);
  await expect(page.getByText(/Ratings from Alberta/)).toBeVisible();
  await expect(page.getByAltText('TMDB')).toHaveCount(0);
  await row.press('Enter');
  await expect(page.getByRole('heading', { name: film.title })).toBeVisible();
  await expect(page.getByRole('link', { name: /Alberta film rating/ })).toHaveAttribute(
    'href',
    film.ratingSource,
  );
  await expect(page.getByAltText('TMDB')).toHaveCount(0);
  expect(await today.accessibilityIssues()).toEqual([]);
});
