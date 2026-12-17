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
      const row = page.getByRole('link', { name: /The Lighthouse Fox/ });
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
  const row = page.getByRole('link', { name: /Flavia/ });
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

test('the film page follows the design at every width', async ({ page, today }) => {
  const film = {
    id: 24,
    title: 'The Lighthouse Fox',
    release: '2026-07-11',
    certificate: 'PG',
    runtime: 94,
    overview: 'A fox keeps the light burning.',
    genres: 'Animation, Adventure',
    poster: '/images/charlie-brown-christmas.jpg',
  };
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, picks: [], films: [film], filmSearch: true } }),
  );
  await today.open();
  await page.getByRole('link', { name: /The Lighthouse Fox/ }).click();
  const title = page.getByRole('heading', { level: 1, name: film.title });
  const poster = page.getByRole('main').locator('img').first();
  const where = page.getByRole('region', { name: 'Where to watch' });
  const overview = page.getByText(film.overview);
  await expect(page.getByText('In theatres · 11 July 2026')).toBeVisible();
  for (const [width, posterWidth, titleSize, beside] of [
    [390, 96, 28, false],
    [768, 160, 40, false],
    [1024, 160, 40, true],
    [1440, 160, 46, true],
  ] as const) {
    await page.setViewportSize({ width, height: 900 });
    await expect(title).toHaveCSS('font-size', titleSize + 'px');
    const [p, t, w, o] = await Promise.all(
      [poster, title, where, overview].map(async (part) => (await part.boundingBox())!),
    );
    expect(p.width).toBe(posterWidth);
    expect(t.x).toBeGreaterThan(p.x + p.width);
    // The overview runs under the poster on a phone and beside it from MD.
    expect(o.x > p.x + p.width).toBe(width >= 768);
    // Where to watch follows the film below LG and is a third of the page beside it from LG.
    expect(w.x > t.x + t.width).toBe(beside);
    if (!beside) expect(w.y).toBeGreaterThan(p.y + p.height);
    // The page fills the shell's content width, so words in the title and the button stay whole.
    const right = Math.max(w.x + w.width, t.x + t.width);
    const margin = width >= 1440 ? (width - 1152) / 2 : width >= 1024 ? 56 : width >= 768 ? 40 : 20;
    expect(Math.abs(right - (width - margin))).toBeLessThanOrEqual(1);
  }
});
