// Acceptance Test
// Traces to: L2-032, L2-033, L2-034, L2-035, L2-036, L2-037, L2-039, L2-085, L2-087
import { day } from '../fixtures/day';
import { test } from '../fixtures/app';
import { openToday } from '../fixtures/today';
import { expect } from '@playwright/test';
test.use({ complete: true, colorScheme: 'dark', viewport: { width: 1060, height: 800 } });
test('sees the verified pick with a source and personal reason', async ({ home }) => {
  await home.open();
  await expect(home.heading('One good thing today, Ada.')).toBeVisible();
  await expect(home.plan('Saturday 11 July')).toBeVisible();
  await expect(home.heading('Splash morning')).toBeVisible();
  await expect(home.plan('Verified today')).toBeVisible();
  await expect(home.page.getByText('Why it fits: Mia loves swimming.')).toBeVisible();
  await expect(home.page.locator('og-pick-art')).toHaveCSS('aspect-ratio', '16 / 8');
  await expect(
    home.link('See the listing for Splash morning (opens in a new tab)'),
  ).toHaveAttribute('href', 'https://example.org/pool');
  expect(await home.accessibilityIssues()).toEqual([]);
});
test.describe('quiet days', () => {
  test.use({ empty: true });
  test('explains when there are no picks', async ({ home }) => {
    await home.open();
    await expect(home.heading('Nothing worth going out for today.')).toBeVisible();
    await expect(
      home.page.getByText(/We checked 0 listings within a 25-minute drive/),
    ).toBeVisible();
    await home.page.getByRole('link', { name: /Tomorrow looks good Splash morning/ }).click();
    await expect(home.page).toHaveURL('/ahead');
  });
});

test('places a compact second option below the lead on mobile and beside it on desktop', async ({
  home,
  page,
}) => {
  const second = {
    ...day.picks[0],
    title: 'Forest walk',
    minutes: 12,
    travel: 'walk',
    price: '$6',
    url: 'https://example.org/walk',
  };
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, picks: [...day.picks, second] } }),
  );
  await page.setViewportSize({ width: 360, height: 780 });
  await home.open();
  await expect(home.heading('Two good things today, Ada.')).toBeVisible();
  const lead = page.getByRole('article', { name: 'Splash morning' });
  const alternative = page.getByRole('region', { name: 'Also good today' });
  await expect(alternative.getByRole('heading', { name: 'Forest walk' })).toBeVisible();
  await expect(alternative.getByText('11:00 AM – 12:00 PM · 12 min walk · $6')).toBeVisible();
  const link = alternative.getByRole('link', { name: /See the listing for Forest walk/ });
  await expect(link).toHaveAttribute('href', second.url);
  await expect(link).toHaveAttribute('rel', 'noopener noreferrer');
  await expect(link).toHaveAttribute('target', '_blank');
  await expect(lead.locator('og-pick-art')).toHaveCSS('aspect-ratio', '16 / 10');
  expect((await alternative.boundingBox())!.y).toBeGreaterThan((await lead.boundingBox())!.y);
  await page.setViewportSize({ width: 1024, height: 800 });
  expect((await alternative.boundingBox())!.x).toBeGreaterThan((await lead.boundingBox())!.x);
  expect(await home.accessibilityIssues()).toEqual([]);
});

test('shows four later dates only from tablet widths and opens Ahead', async ({ home, page }) => {
  await page.setViewportSize({ width: 767, height: 850 });
  await home.open();
  await expect(home.heading('Splash morning')).toBeVisible();
  await expect(home.heading('Coming up')).not.toBeVisible();
  await page.setViewportSize({ width: 768, height: 850 });
  const preview = page.getByRole('region', { name: 'Coming up' });
  await expect(preview.getByRole('listitem')).toHaveCount(4);
  await expect(preview.locator('time')).toHaveText(['Sun 12', 'Mon 13', 'Tue 14', 'Wed 15']);
  await home.link('Whole week →').click();
  await expect(page).toHaveURL('/ahead');
});

test('keeps keyboard focus above the fixed tabs and welcome message', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 780 });
  await openToday(page, 'success');
  await page.getByRole('link', { name: 'Oggio' }).focus();
  const dismiss = page.getByRole('button', { name: 'Dismiss' });
  for (let i = 0; i < 16; i++) {
    await page.keyboard.press('Tab');
    const focused = page.locator(':focus-visible');
    await expect(focused).toHaveCSS('outline-width', '2px');
    const visible = await focused.evaluate((target) =>
      [...target.getClientRects()].every(({ left, top, width, height }) =>
        target.contains(document.elementFromPoint(left + width / 2, top + height / 2)),
      ),
    );
    expect(visible, 'No part of the focused link should be behind a fixed element').toBe(true);
    if (await dismiss.evaluate((button) => button === document.activeElement)) break;
  }
  await expect(dismiss).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(dismiss).not.toBeVisible();
});

test('retries in place and keeps the daily pick when the preview fails', async ({ page }) => {
  await openToday(page, 'error');
  const navigations: string[] = [];
  page.on('framenavigated', (frame) => navigations.push(frame.url()));
  await page.route('**/api/today', (route) => route.fulfill({ json: day }));
  await page.route('**/api/forecast?days=7', (route) => route.fulfill({ status: 503 }));
  const preview = page.waitForResponse('**/api/forecast?days=7');
  await page.getByRole('button', { name: 'Try again' }).click();
  expect((await preview).status()).toBe(503);
  await expect(page.getByRole('heading', { name: 'Splash morning' })).toBeVisible();
  await expect(page.getByRole('alert')).not.toBeVisible();
  await expect(page.getByRole('heading', { name: 'Coming up' })).not.toBeVisible();
  expect(navigations).toEqual([]);
});

test('reflows the cards and notice when text is enlarged to 200%', async ({ page }) => {
  await openToday(page, 'success');
  await page.addStyleTag({ content: ':root { font-size: 200% }' });
  const dismiss = page.getByRole('button', { name: 'Dismiss' });
  for (const width of [320, 768, 992, 1280]) {
    await page.setViewportSize({ width, height: 780 });
    await expect(dismiss).toBeInViewport({ ratio: 1 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
  await dismiss.click();
  await expect(page.getByRole('region', { name: 'Also good today' })).toBeVisible();
});

test('fits a local image and restores the illustration if it cannot be decoded', async ({
  page,
  home,
}) => {
  const imagePath = '/images/outing.svg';
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, picks: [{ ...day.picks[0], imagePath }] } }),
  );
  await page.route('**' + imagePath, (route) =>
    route.fulfill({ path: 'projects/oggio/public/favicon.svg' }),
  );
  await home.open();
  const art = page.locator('og-pick-art');
  const photo = art.locator('img');
  await expect(photo).toHaveAttribute('alt', '');
  await expect(photo).toHaveCSS('object-fit', 'cover');
  await photo.evaluate((img: HTMLImageElement) => img.decode());
  const size = await art.boundingBox();
  await page.route('**' + imagePath, (route) =>
    route.fulfill({ contentType: 'image/svg+xml', body: 'broken' }),
  );
  await page.reload();
  await expect(art.locator('svg')).toBeVisible();
  await expect(photo).not.toBeAttached();
  expect(await art.boundingBox()).toEqual(size);
});
