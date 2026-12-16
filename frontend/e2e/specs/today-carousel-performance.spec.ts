// Acceptance Test
// Traces to: L2-151
// Description: Paint the picks before the rows, and with 15 rows request only nearby images and shift nothing.
import { carouselDay, manyRows } from '../fixtures/carousels';
import { day } from '../fixtures/day';
import { expect, test as app } from '../fixtures/app';
import { TodayCarouselsPage } from '../pages/today-carousels';

const test = app.extend<{ rows: TodayCarouselsPage }>({
  rows: async ({ api, page }, use) => {
    void api;
    await use(new TodayCarouselsPage(page));
  },
});

test.use({ complete: true, viewport: { width: 390, height: 844 } });

/** Fifteen rows, each card with its own image. */
const illustrated = {
  ...manyRows,
  carousels: manyRows.carousels.map((row, index) => ({
    ...row,
    events: row.events.map((event, card) => ({
      ...event,
      imagePath: `/images/row${index}-card${card}.jpg`,
    })),
  })),
};

test('shows the picks while the rows are still being read', async ({ page, rows }) => {
  let release!: () => void;
  const held = new Promise<void>((done) => (release = done));
  await page.route('**/api/today', (route) => route.fulfill({ json: day }));
  await page.route('**/images/missing.jpg', (route) =>
    route.fulfill({ contentType: 'image/jpeg', body: 'not an image' }),
  );
  await page.route('**/api/today/carousels', async (route) => {
    await held;
    await route.fulfill({ json: carouselDay });
  });
  await rows.open();
  await expect(rows.heading('Splash morning')).toBeVisible();
  await expect(rows.placeholders).toBeVisible();
  release();
  await expect(rows.rows).toHaveCount(3);
});

test('requests only nearby images and shifts nothing with 15 rows', async ({ page, rows }) => {
  const requested: string[] = [];
  await rows.watchLayoutShift();
  await page.route('**/api/today', (route) => route.fulfill({ json: day }));
  let release!: () => void;
  const held = new Promise<void>((done) => (release = done));
  await page.route('**/api/today/carousels', async (route) => {
    await held;
    await route.fulfill({ json: illustrated });
  });
  await page.route('**/images/row*', (route) => {
    requested.push(new URL(route.request().url()).pathname);
    return route.fulfill({ path: 'projects/oggio/public/images/charlie-brown-christmas.jpg' });
  });
  await rows.open();
  // Count only what the rows move, from the moment the picks are on screen.
  await expect(rows.placeholders).toBeVisible();
  await rows.restartLayoutShift();
  release();
  await expect(rows.rows).toHaveCount(15);
  await page.waitForLoadState('networkidle');
  expect(requested.filter((path) => path.startsWith('/images/row14-'))).toEqual([]);
  expect(requested.length).toBeLessThan(15 * 10);
  expect(await rows.layoutShift()).toBeLessThanOrEqual(0.1);

  const last = illustrated.carousels[14].title;
  await rows.showRow(last);
  await expect.poll(() => requested.some((path) => path.startsWith('/images/row14-'))).toBe(true);
  expect(await rows.layoutShift()).toBeLessThanOrEqual(0.1);
});
