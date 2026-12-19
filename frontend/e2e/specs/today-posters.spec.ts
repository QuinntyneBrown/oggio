// Acceptance Test
// Traces to: L2-136, L2-137, L2-244
// Description: Carousels on Today are rows of tall poster cards with a heart to save each event.
import type { Page } from '@playwright/test';
import { carouselDay } from '../fixtures/carousels';
import { day } from '../fixtures/day';
import { expect, test as app } from '../fixtures/app';
import { TodayCarouselsPage } from '../pages/today-carousels';

const test = app.extend<{ rows: TodayCarouselsPage }>({
  rows: async ({ api, page }, use) => {
    void api;
    await use(new TodayCarouselsPage(page));
  },
});

test.use({ complete: true, viewport: { width: 1060, height: 800 } });

const today = { ...day, travelLimit: 25, travelMode: 'drive' };

async function serve(page: Page) {
  await page.route('**/api/today', (route) => route.fulfill({ json: today }));
  await page.route('**/api/today/carousels', (route) => route.fulfill({ json: carouselDay }));
  await page.route('**/images/missing.jpg', (route) =>
    route.fulfill({ contentType: 'image/jpeg', body: 'not an image' }),
  );
}

const poster = (page: Page, row: string, index: number) =>
  page.getByRole('region', { name: row, exact: true }).getByRole('listitem').nth(index);

test('draws each event as a 2:3 poster with its day, time, venue and price', async ({
  page,
  rows,
}) => {
  await serve(page);
  await rows.open();
  const picnic = poster(page, 'This afternoon', 0);
  await expect(picnic.locator('.when')).toHaveText('Today · 4:00 PM');
  await expect(picnic.locator('.where')).toHaveText('Main Library · $6');
  await expect(picnic.locator('.where b')).toHaveText('$6');
  // A scored event shows no score on the card; an unscored one says New.
  await expect(picnic.locator('.art')).not.toContainText('90');
  await expect(poster(page, 'This afternoon', 1).locator('.new')).toHaveText('New');
  await expect(poster(page, 'This afternoon', 2).locator('.when')).toHaveText('Tomorrow · 9:00 AM');
  await expect(poster(page, 'This afternoon', 3).locator('.where')).toHaveText(
    'Main Library · Free',
  );
  const art = await picnic.locator('.art').boundingBox();
  expect(art!.height / art!.width).toBeCloseTo(1.5, 1);
});

test('fits five and a quarter posters across a wide row with 20 px gaps', async ({
  page,
  rows,
}) => {
  await serve(page);
  await rows.open();
  const list = await rows.list('Free today').boundingBox();
  const first = await poster(page, 'Free today', 0).boundingBox();
  const second = await poster(page, 'Free today', 1).boundingBox();
  expect(second!.x - (first!.x + first!.width)).toBeCloseTo(20, 0);
  const inner = list!.width - 2 * (first!.x - list!.x);
  expect(first!.width).toBeCloseTo((inner - 80) / 5.25, -1);
});

test('names See all and the edge buttons after the row', async ({ page, rows }) => {
  await serve(page);
  await rows.open();
  const row = rows.row('Free today');
  const all = row.getByRole('link', { name: 'See all 22 in Free today' });
  await expect(all).toHaveText('See all');
  await expect(all).toHaveAttribute('href', '/today/carousels/free-today');
  await expect(row.getByRole('button', { name: 'Back through Free today' })).toHaveCount(0);
  const more = row.getByRole('button', { name: 'More in Free today' });
  await expect(more).toBeVisible();
  await more.click();
  await expect(row.getByRole('button', { name: 'Back through Free today' })).toBeVisible();
});

test('the heart saves the event and stays pressed', async ({ page, rows }) => {
  await serve(page);
  const sent: unknown[] = [];
  await page.route('**/api/household/records', (route) => {
    sent.push(route.request().postDataJSON());
    return route.fulfill({ status: 204 });
  });
  await rows.open();
  const title = 'Storytelling picnic in the park with the Ottawa Public Library';
  const heart = page.getByRole('button', { name: 'Save ' + title, exact: true });
  await expect(heart).toHaveAttribute('aria-pressed', 'false');
  await heart.click();
  const saved = page.getByRole('button', { name: 'Saved ' + title, exact: true });
  await expect(saved).toHaveAttribute('aria-pressed', 'true');
  expect(sent).toEqual([{ listingId: 'picnic' }]);
});

test('a failed save leaves the heart unpressed and says so', async ({ page, rows }) => {
  await serve(page);
  await page.route('**/api/household/records', (route) => route.fulfill({ status: 503 }));
  await rows.open();
  const heart = page.getByRole('button', { name: 'Save Outing a0', exact: true });
  await heart.click();
  await expect(page.getByText('Couldn’t save this event.')).toBeVisible();
  await expect(heart).toHaveAttribute('aria-pressed', 'false');
});
