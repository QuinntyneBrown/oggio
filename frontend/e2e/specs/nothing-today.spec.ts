// Acceptance Test
// Traces to: L2-035, L2-037, L2-048, L2-086, L2-087
// Description: Read a quiet day, follow tomorrow by keyboard and distinguish failed checks.
import { expect, test, type Route } from '@playwright/test';
import { openToday } from '../fixtures/today';
import { Home } from '../pages/home';

const heading = 'Nothing worth going out for today.';
const reason = 'Why it fits: Luca loves live music, a 9-minute drive away. It starts after Mass.';

for (const layout of ['phone', 'desktop']) {
  test('Nothing today links to the same Sunday outing in Ahead on ' + layout, async ({ page }) => {
    const phone = layout === 'phone';
    await page.setViewportSize(phone ? { width: 360, height: 780 } : { width: 1280, height: 900 });
    await page.emulateMedia({ colorScheme: phone ? 'light' : 'dark' });
    await openToday(page, 'empty');
    const home = new Home(page);
    await home.link('Ahead').click();
    await expect(home.link('Ahead')).toHaveAttribute('aria-current', 'page');
    await home.link('Today').click();
    const main = page.getByRole('main');
    await expect(home.heading(heading)).toBeFocused();
    await expect(main.locator('p')).toHaveText(
      'We checked 14 listings within a 25-minute drive. None suited Leo and Ada around Ada’s Ballet. A slow day at home is a fine plan, Maya.',
    );
    await expect(main.getByRole('img')).toHaveCount(0);
    const preview = main.getByRole('link');
    await expect(preview).toHaveAccessibleName(
      'Tomorrow looks good Sunday songs and stories ' + reason,
    );
    await expect(preview).toHaveAttribute('href', '/ahead');
    await page.keyboard.press('Tab');
    await expect(preview).toBeFocused();
    await expect(preview).toHaveCSS('outline-width', '2px');
    await page.keyboard.press('Enter');
    await expect(page).toHaveURL('/ahead');
    await expect(page).toHaveTitle('Ahead · Oggio');
    await expect(home.days.nth(1)).toContainText('Sunday songs and stories');
    await page.getByRole('tab', { name: 'Next 30 days' }).click();
    await page.locator('summary').filter({ hasText: 'Sun, Jun 14' }).click();
    await expect(home.heading('Sunday songs and stories')).toBeVisible();
    await expect(page.getByRole('article').getByText(reason, { exact: true })).toBeVisible();
  });
}

test('an empty catalog gives a real zero with no invented plans or preview', async ({ page }) => {
  const household = { next: null, steps: [{ key: 'name', values: ['Noor'] }] };
  const week = Array.from({ length: 7 }, (_, i) => ({
    date: '2026-06-' + (13 + i),
    checkedCount: 0,
    travelMode: 'walk',
    travelLimit: 20,
    confidence: 'No picks',
    picks: [],
  }));
  await page.route('**/api/household', (route) => route.fulfill({ json: household }));
  await page.route('**/api/today', (route) => route.fulfill({ json: week[0] }));
  await page.route('**/api/forecast?days=7', (route) => route.fulfill({ json: week }));
  const forecast = page.waitForResponse('**/api/forecast?days=7');
  await page.goto('/today');
  await (await forecast).finished();
  const main = page.getByRole('main');
  await expect(main.getByRole('heading')).toHaveText(heading);
  await expect(main.locator('p')).toHaveText(
    'We checked 0 listings within a 20-minute walk. A slow day at home is a fine plan, Noor.',
  );
  expect(await new Home(page).accessibilityIssues()).toEqual([]);
  await expect(main.getByRole('link')).toHaveCount(0);
  await expect(main.getByRole('article')).toHaveCount(0);
});

test('a failed daily check retries in place and a failed preview keeps the answer', async ({
  page,
}) => {
  await openToday(page, 'error');
  const main = page.getByRole('main');
  await expect(page.getByRole('alert')).toContainText('We couldn’t check today’s plans.');
  await expect(main).not.toContainText('We checked');
  const navigations: string[] = [];
  page.on('framenavigated', (frame) => navigations.push(frame.url()));
  const hold = (url: string) =>
    new Promise<Route>((resolve, reject) => {
      page.route(url, resolve, { times: 1 }).catch(reject);
    });
  const daily = hold('**/api/today');
  const preview = hold('**/api/forecast?days=7');
  await page.getByRole('button', { name: 'Try again' }).click();
  const retry = await daily;
  await expect(page.getByRole('region', { name: 'Finding today’s picks' })).toBeVisible();
  await expect(main).not.toContainText('We checked');
  await retry.fulfill({
    json: { date: '2026-06-13', checkedCount: 3, travelMode: 'walk', travelLimit: 15, picks: [] },
  });
  const message =
    'We checked 3 listings within a 15-minute walk. None suited Leo and Ada. A slow day at home is a fine plan, Maya.';
  await expect(main.locator('p')).toHaveText(message);
  const response = page.waitForResponse('**/api/forecast?days=7');
  await (await preview).fulfill({ status: 503 });
  expect((await response).status()).toBe(503);
  await expect(page.getByRole('heading', { name: heading })).toBeVisible();
  await expect(main.locator('p')).toHaveText(message);
  await expect(main.getByRole('link')).toHaveCount(0);
  await expect(page.getByRole('alert')).toHaveCount(0);
  expect(navigations).toEqual([]);
});
