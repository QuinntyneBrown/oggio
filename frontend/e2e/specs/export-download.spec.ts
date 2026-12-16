// Acceptance Test
// Traces to: L2-214
// Description: The emailed link opens a page that downloads once, only for its signed-in owner, and never leaves the token in the address.
import type { Page, Route } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { ExportDownloadPage } from '../pages/export-download';

test.use({ complete: true, mocked: false });

const token = 'A'.repeat(43);
const link = `/account/export#t=${token}`;

async function owner(
  page: Page,
  download?: (route: Route) => unknown,
  size: number | null = 14336,
) {
  await signedIn(page, maya);
  const sent: string[] = [];
  await page.route('**/api/account/export/details', (route) =>
    size === null ? route.fulfill({ status: 404, json: {} }) : route.fulfill({ json: { size } }),
  );
  await page.route('**/api/account/export/download', (route) => {
    sent.push(route.request().postDataJSON().token);
    if (download) return download(route);
    return route.fulfill({
      headers: {
        'content-type': 'application/json',
        'content-disposition': 'attachment; filename="oggio-data-2026-06-13.json"',
      },
      body: '{}',
    });
  });
  return sent;
}

async function stranger(page: Page) {
  await page.route('**/api/account', (route) => route.fulfill({ status: 401, json: {} }));
  await page.route('**/api/auth/state', (route) =>
    route.fulfill({
      json: {
        configured: true,
        pendingEmail: null,
        pendingExpiresInMs: null,
        pendingVersion: null,
      },
    }),
  );
}

const heading = (page: Page) => page.getByRole('heading', { level: 1 });
const button = (page: Page) => page.getByRole('button', { name: 'Download my data' });

test('the owner downloads the file, and only by pressing the button', async ({ page }) => {
  const sent = await owner(page);
  await page.goto(link);
  await expect(heading(page)).toHaveText('Your data is ready');
  await expect(page).toHaveTitle('Download your data');
  // One column with its own wordmark: no second header pushes the button off the screen.
  await expect(page.getByRole('img', { name: 'Oggio' })).toHaveCount(1);
  await expect(button(page)).toBeInViewport({ ratio: 1 });
  await expect(page).toHaveURL(/\/account\/export$/);
  await expect(page.getByText('One file, 14 KB. The link works once.')).toBeVisible();
  await expect(page.locator('meta[name=robots]')).toHaveAttribute('content', 'noindex');
  await expect(page.getByRole('link', { name: 'Open My Account' })).toBeVisible();
  expect(sent).toEqual([]);
  const saved = page.waitForEvent('download');
  await button(page).click();
  expect((await saved).suggestedFilename()).toBe('oggio-data-2026-06-13.json');
  expect(sent).toEqual([token]);
  await expect(
    page.getByText('Your file is downloading. The link has now been used.'),
  ).toBeVisible();
  await expect(heading(page)).toBeFocused();
});

test('says it is preparing while it waits, and asks once', async ({ page }) => {
  let release!: () => void;
  const held = new Promise<void>((resolve) => (release = resolve));
  const sent = await owner(page, async (route) => {
    await held;
    await route.fulfill({ body: '{}' });
  });
  await page.goto(link);
  await button(page).click();
  const busy = page.getByRole('button', { name: /Preparing your file/ });
  await expect(busy).toHaveAttribute('aria-busy', 'true');
  await busy.click({ force: true });
  release();
  await expect(page.getByText(/The link has now been used/)).toBeVisible();
  expect(sent).toHaveLength(1);
});

test('a refused link reads as expired', async ({ page }) => {
  await owner(page, (route) => route.fulfill({ status: 404, json: {} }), null);
  await page.goto(link);
  // Nothing about the link is said until the button is pressed.
  await expect(page.getByText('One file. The link works once.')).toBeVisible();
  await button(page).click();
  await expect(heading(page)).toHaveText('This link has expired');
  await expect(
    page.getByText(
      'Links to your data work once, for 7 days. Open My Account to ask for a new file.',
    ),
  ).toBeVisible();
  await expect(page.getByRole('link', { name: 'Open My Account' })).toBeVisible();
});

test('a transfer that fails can be tried again', async ({ page }) => {
  let tries = 0;
  await owner(page, (route) => (tries++ ? route.fulfill({ body: '{}' }) : route.abort()));
  await page.goto(link);
  await button(page).click();
  await expect(page.getByRole('alert')).toContainText('Couldn’t download your file.');
  await button(page).click();
  await expect(page.getByText(/The link has now been used/)).toBeVisible();
});

test('a signed-out visitor signs in and comes back to the same link', async ({ page }) => {
  const download = new ExportDownloadPage(page);
  await stranger(page);
  let returnTo = '';
  await page.route('**/api/auth/google/start', (route) => {
    returnTo = route.request().postDataJSON().returnTo;
    // Google sends the browser back to the page it was asked to.
    return route.fulfill({ json: { url: '/account/export' } });
  });
  await page.goto(link);
  await expect(heading(page)).toHaveText('Sign in to download');
  await expect(
    page.getByText(
      'For your safety, your file only downloads when you’re signed in to Oggio as the account it belongs to.',
    ),
  ).toBeVisible();
  await expect(page).toHaveURL(/\/account\/export$/);
  expect(await download.hasStoredLink()).toBe(false);
  await page.unroute('**/api/account');
  await owner(page);
  await download.signIn.press('Enter');
  await expect(heading(page)).toHaveText('Your data is ready');
  expect(returnTo).toBe('/account/export');
  expect(await download.hasStoredLink()).toBe(false);
});

test('discards the token when sign-in takes ten minutes', async ({ page }) => {
  const download = new ExportDownloadPage(page);
  await stranger(page);
  await page.clock.install();
  await page.route('**/api/auth/google/start', (route) =>
    route.fulfill({ json: { url: '/test-google' } }),
  );
  await page.route('**/test-google', (route) =>
    route.fulfill({ contentType: 'text/html', body: 'Waiting for sign-in' }),
  );
  await page.goto(link);
  await download.signIn.press('Enter');
  await expect(page).toHaveURL(/\/test-google$/);
  expect(await download.hasStoredLink()).toBe(true);
  await page.clock.fastForward(600_000);
  await page.unroute('**/api/account');
  const sent = await owner(page);
  await page.goto('/account/export');
  await expect(download.heading('This link has expired')).toBeVisible();
  expect(await download.hasStoredLink()).toBe(false);
  expect(sent).toEqual([]);
});

test('a visit with no link reads as expired', async ({ page }) => {
  await owner(page);
  await page.goto('/account/export');
  await expect(heading(page)).toHaveText('This link has expired');
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`fits 320 px with no axe violations in ${colorScheme}`, async ({ page }) => {
    const { default: AxeBuilder } = await import('@axe-core/playwright');
    await owner(page);
    await page.emulateMedia({ colorScheme });
    await page.setViewportSize({ width: 320, height: 640 });
    await page.goto(link);
    await expect(button(page)).toBeVisible();
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
    expect(
      await page.evaluate(() => document.documentElement.scrollWidth - innerWidth),
    ).toBeLessThanOrEqual(0);
    expect((await button(page).boundingBox())!.height).toBeGreaterThanOrEqual(44);
  });
}
