// Acceptance Test
// Traces to: L2-211, L2-215
// Description: A family asks for its data from My Account, is told what happens next, and sees a pending or failed request.
import type { Page, Route } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

test.use({ complete: true, mocked: false });

type Export = { status: string; requestedAt: string | null };
const none: Export = { status: 'none', requestedAt: null };
const requestedAt = '2026-06-13T13:42:00Z';

async function account(page: Page, state: Export | null = none, post?: (r: Route) => unknown) {
  let current = state;
  await signedIn(page, maya, (route) =>
    route.fulfill({ json: current ? { ...maya, export: current } : maya }),
  );
  const asked: string[] = [];
  await page.route('**/api/account/export', (route) => {
    asked.push(route.request().postData() ?? '');
    if (post) return post(route);
    current = { status: 'pending', requestedAt };
    return route.fulfill({ status: 202, json: current });
  });
  return asked;
}

const section = (page: Page) => page.getByRole('region', { name: 'Your data' });
const download = (page: Page) => section(page).getByRole('button', { name: 'Download my data' });
const pendingLine = (page: Page) => section(page).getByText(/On its way to maya\.rossi@gmail\.com/);

test('offers no download while export is off', async ({ page }) => {
  await account(page, null);
  await page.goto('/account');
  await expect(page.getByRole('heading', { name: 'Sign out' })).toBeVisible();
  await expect(download(page)).toHaveCount(0);
});

test('asks once, stays focused while busy, then says the file is on its way', async ({ page }) => {
  let release!: () => void;
  const held = new Promise<void>((resolve) => (release = resolve));
  const asked = await account(page, none, async (route) => {
    await held;
    await route.fulfill({ status: 202, json: { status: 'pending', requestedAt } });
  });
  await page.goto('/account');
  await expect(section(page)).toContainText(
    'Everything you’ve told us, the plans you’ve added and the picks we’ve made, in one file.',
  );
  expect(asked).toEqual([]);
  await download(page).click();
  const busy = section(page).getByRole('button', { name: /Requesting/ });
  await expect(busy).toHaveAttribute('aria-busy', 'true');
  await expect(busy).toHaveAttribute('aria-disabled', 'true');
  await expect(busy).toBeFocused();
  await page.keyboard.press('Enter');
  release();
  await expect(
    page.getByText('Getting your file ready. We’ll email it to you within an hour.'),
  ).toBeVisible();
  expect(asked).toEqual(['']);
  await expect(pendingLine(page)).toContainText(
    /Requested at \d{1,2}:42 [AP]M; it can take up to an hour\./,
  );
  await expect(download(page)).toHaveAttribute('aria-disabled', 'true');
  await expect(download(page)).toHaveAccessibleDescription(/On its way to/);
  await download(page).click({ force: true });
  expect(asked).toHaveLength(1);
  await page.getByRole('button', { name: 'OK' }).click();
  await expect(page.getByText(/Getting your file ready/)).toHaveCount(0);
});

for (const [answer, message, role] of [
  [200, 'We’re already getting your file ready. Check your email within the hour.', 'status'],
  [429, 'You’ve asked for your data a few times today. Try again tomorrow.', 'alert'],
  [500, 'Couldn’t start your download. Please try again.', 'alert'],
] as const) {
  test(`answers ${answer} with its own message`, async ({ page }) => {
    await account(page, none, (route) =>
      route.fulfill({
        status: answer,
        json: answer === 200 ? { status: 'pending', requestedAt, alreadyPending: true } : {},
      }),
    );
    await page.goto('/account');
    await download(page).click();
    await expect(page.getByRole(role).filter({ hasText: message })).toBeVisible();
    await expect(download(page)).toBeVisible();
  });
}

test('sends an ended session to sign in', async ({ page }) => {
  await account(page, none, (route) => route.fulfill({ status: 401, json: {} }));
  await page.goto('/account');
  await download(page).click();
  await expect(page).toHaveURL(/\/sign-in\?return=%2Faccount/);
});

// The server gives the time with the household's offset (L2-215).
test.describe('on a device in another zone', () => {
  test.use({ timezoneId: 'Asia/Tokyo' });

  test('shows the time the request was made at home', async ({ page }) => {
    await account(page, { status: 'pending', requestedAt: '2026-06-13T06:42:00-07:00' });
    await page.goto('/account');
    await expect(pendingLine(page)).toContainText(/Requested at 6:42 AM;/);
  });
});

test('shows a failed export as an alert that tries again', async ({ page }) => {
  const asked = await account(page, { status: 'failed', requestedAt });
  await page.goto('/account');
  const alert = section(page).getByRole('alert');
  await expect(alert).toContainText('We couldn’t send your file.');
  await expect(alert).toContainText(
    'Nothing is lost. Try again, and we’ll send it to maya.rossi@gmail.com.',
  );
  await expect(download(page)).toHaveCount(0);
  await alert.getByRole('button', { name: 'Try again' }).click();
  await expect(pendingLine(page)).toBeVisible();
  expect(asked).toHaveLength(1);
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`reflows at 320 px with no axe violations in ${colorScheme}`, async ({ page }) => {
    const { default: AxeBuilder } = await import('@axe-core/playwright');
    await account(page, { status: 'pending', requestedAt });
    await page.emulateMedia({ colorScheme });
    await page.setViewportSize({ width: 320, height: 700 });
    await page.goto('/account');
    await expect(pendingLine(page)).toBeVisible();
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
    expect(
      await page.evaluate(() => document.documentElement.scrollWidth - innerWidth),
    ).toBeLessThanOrEqual(0);
    expect((await download(page).boundingBox())!.height).toBeGreaterThanOrEqual(44);
  });
}

test('reads the status from the server again on the next visit', async ({ page }) => {
  await account(page);
  let reads = 0;
  page.on('request', (request) => {
    if (new URL(request.url()).pathname === '/api/account') reads++;
  });
  await page.goto('/account');
  await download(page).click();
  await expect(pendingLine(page)).toBeVisible();
  // A move inside the app, so nothing is loaded again for it.
  await page.evaluate(() => {
    history.pushState(null, '', '/terms');
    dispatchEvent(new PopStateEvent('popstate'));
  });
  await expect(page.getByRole('heading', { name: 'Your data' })).toHaveCount(0);
  const before = reads;
  await page.goBack();
  await expect(pendingLine(page)).toBeVisible();
  expect(reads).toBe(before + 1);
});
