// Acceptance Test
// Traces to: L2-032, L2-033, L2-034, L2-035, L2-036, L2-037, L2-039, L2-085, L2-087
// Description: Today shows the verified pick with a source and reason, handles quiet days and retries, and keeps focus and reflow usable.
import { day } from '../fixtures/day';
import { expect, test } from '../fixtures/app';
import { openToday } from '../fixtures/today';
test.use({ complete: true, colorScheme: 'dark', viewport: { width: 1060, height: 800 } });
test('sees the verified pick with a source and personal reason', async ({ today }) => {
  await today.open();
  await expect(today.heading('One good thing today, Ada.')).toBeVisible();
  await expect(today.text('Saturday 11 July')).toBeVisible();
  await expect(today.heading('Splash morning')).toBeVisible();
  await expect(today.text('Verified today')).toBeVisible();
  await expect(today.page.getByText('Why it fits: Mia loves swimming.')).toBeVisible();
  await expect(today.art).toHaveCSS('aspect-ratio', '16 / 8');
  await expect(today.listing('Splash morning')).toHaveAttribute('href', 'https://example.org/pool');
  expect(await today.accessibilityIssues()).toEqual([]);
});
test.describe('quiet days', () => {
  test.use({ empty: true });
  test('explains when there are no picks', async ({ today, page }) => {
    await today.open();
    await expect(today.heading('Nothing worth going out for today.')).toBeVisible();
    await expect(page.getByText(/We checked 0 listings within a 25-minute drive/)).toBeVisible();
    await expect(today.tomorrow).toHaveAccessibleName(/^Tomorrow looks good Splash morning/);
    await today.tomorrow.click();
    await expect(page).toHaveURL('/ahead');
  });
});

test('places a compact second option below the lead on mobile and beside it on desktop', async ({
  today,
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
  await today.open();
  await expect(today.heading('Two good things today, Ada.')).toBeVisible();
  const lead = today.pick('Splash morning');
  const alternative = today.alternative;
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
  expect(await today.accessibilityIssues()).toEqual([]);
});

test('shows four later dates only from tablet widths and opens Ahead', async ({ today, page }) => {
  await page.setViewportSize({ width: 767, height: 850 });
  await today.open();
  await expect(today.heading('Splash morning')).toBeVisible();
  await expect(today.heading('Coming up')).not.toBeVisible();
  await page.setViewportSize({ width: 768, height: 850 });
  const preview = today.preview;
  await expect(preview.getByRole('listitem')).toHaveCount(4);
  await expect(preview.locator('time')).toHaveText(['Sun 12', 'Mon 13', 'Tue 14', 'Wed 15']);
  await today.wholeWeek.click();
  await expect(page).toHaveURL('/ahead');
});

// These open Today through their own API routes.
test.describe(() => {
  test.use({ mocked: false });

  test('keeps keyboard focus above the fixed tabs and welcome message', async ({ today, page }) => {
    await page.setViewportSize({ width: 360, height: 780 });
    await openToday(page, 'success');
    await today.nav.brand.focus();
    const dismiss = today.dismiss;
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

  test('retries in place and keeps the daily pick when the preview fails', async ({
    today,
    page,
  }) => {
    await openToday(page, 'error');
    const navigations: string[] = [];
    page.on('framenavigated', (frame) => navigations.push(frame.url()));
    await page.route('**/api/today', (route) => route.fulfill({ json: day }));
    await page.route('**/api/forecast?days=7', (route) => route.fulfill({ status: 503 }));
    const preview = page.waitForResponse('**/api/forecast?days=7');
    await today.tryAgain.click();
    expect((await preview).status()).toBe(503);
    await expect(page.getByRole('heading', { name: 'Splash morning' })).toBeVisible();
    await expect(today.alert).not.toBeVisible();
    await expect(page.getByRole('heading', { name: 'Coming up' })).not.toBeVisible();
    expect(navigations).toEqual([]);
  });

  test('reflows the cards and notice when text is enlarged to 200%', async ({ today, page }) => {
    await openToday(page, 'success');
    await page.addStyleTag({ content: ':root { font-size: 200% }' });
    const dismiss = today.dismiss;
    for (const width of [320, 768, 992, 1280]) {
      await page.setViewportSize({ width, height: 780 });
      await expect(dismiss).toBeInViewport({ ratio: 1 });
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    }
    await dismiss.click();
    await expect(today.alternative).toBeVisible();
  });
});

test('fits a local image and restores the illustration if it cannot be decoded', async ({
  page,
  today,
}) => {
  const imagePath = '/images/outing.svg';
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, picks: [{ ...day.picks[0], imagePath }] } }),
  );
  await page.route('**' + imagePath, (route) =>
    route.fulfill({ path: 'projects/oggio/public/favicon.svg' }),
  );
  await today.open();
  const art = today.art;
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
