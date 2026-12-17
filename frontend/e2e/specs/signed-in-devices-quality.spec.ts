// Acceptance Test
// Traces to: L2-207, L2-208, L2-209
// Description: The device list and its question fit every screen, read well by keyboard and screen reader, keep nothing in the browser and load beside the account.
import type { Locator, Page } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { measureFocusRing } from '../fixtures/focus-ring';
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

const device = (name: string, current = false) => ({
  name,
  kind: 'computer',
  place: 'Ottawa',
  lastActiveAt: '2026-06-02T12:00:00Z',
  current,
});
const list = [device('Chrome on Mac', true), device('Safari on iPhone')];

async function devices(page: Page) {
  await page.route('**/api/account/sessions', (route) =>
    route.fulfill({ json: { sessions: list } }),
  );
}

const section = (page: Page) => page.getByRole('region', { name: 'Signed in on' });
const open = (page: Page) => page.getByRole('button', { name: 'Sign out of other devices' });
const heading = (page: Page) => page.getByRole('heading', { name: 'Signed in on' });
const dialog = (page: Page) => page.getByRole('alertdialog');
const box = async (of: ReturnType<typeof open>) => (await of.boundingBox())!;

test.beforeEach(async ({ account, page }) => {
  await signedIn(page, account && maya);
  await devices(page);
});

test('on a phone the action wraps under the heading and the answers stack', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.setViewportSize({ width: 360, height: 780 });
  await page.goto('/account');
  const title = await box(heading(page));
  const button = await box(open(page));
  // Beside the heading where both fit, otherwise under it and left-aligned.
  if (button.y >= title.y + title.height) expect(Math.round(button.x)).toBe(Math.round(title.x));
  else expect(button.x).toBeGreaterThan(title.x + title.width);
  expect(button.height).toBeGreaterThanOrEqual(44);
  await expect(section(page).getByRole('listitem').first()).toHaveCSS('padding-top', '12px');
  await open(page).click();
  const panel = await box(dialog(page).locator('.dialog__panel'));
  const confirm = await box(dialog(page).getByRole('button', { name: 'Sign them out' }));
  const cancel = await box(dialog(page).getByRole('button', { name: 'Cancel' }));
  expect(panel.width).toBeLessThanOrEqual(448);
  expect(panel.y).toBeGreaterThan(20);
  expect(confirm.y).toBeLessThan(cancel.y);
  expect(Math.round(confirm.width)).toBe(Math.round(cancel.width));
  expect(Math.min(confirm.height, cancel.height)).toBeGreaterThanOrEqual(44);
});

test('from a tablet the action ends the heading row and Cancel is on the left', async ({
  page,
}) => {
  await page.setViewportSize({ width: 800, height: 900 });
  await page.goto('/account');
  const title = await box(heading(page));
  const button = await box(open(page));
  expect(button.y).toBeLessThan(title.y + title.height);
  expect(button.x).toBeGreaterThan(title.x + title.width);
  await expect(section(page).getByRole('listitem').first()).toHaveCSS('padding-top', '16px');
  await open(page).click();
  const confirm = await box(dialog(page).getByRole('button', { name: 'Sign them out' }));
  const cancel = await box(dialog(page).getByRole('button', { name: 'Cancel' }));
  expect(cancel.x).toBeLessThan(confirm.x);
  expect(Math.abs(cancel.y - confirm.y)).toBeLessThanOrEqual(2);
});

test('at 320 px nothing scrolls sideways', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto('/account');
  await expect(open(page)).toBeVisible();
  const wide = () => page.evaluate(() => document.documentElement.scrollWidth - innerWidth);
  expect(await wide()).toBeLessThanOrEqual(0);
  await open(page).click();
  expect(await wide()).toBeLessThanOrEqual(0);
});

test('the list is named by its heading and Tab passes the rows by', async ({ page }) => {
  await page.goto('/account');
  await expect(page.getByRole('list', { name: 'Signed in on' })).toBeVisible();
  await expect(section(page).getByRole('listitem').first()).toHaveText(
    /Chrome on Mac\s*Ottawa ·.*This device\s*$/,
  );
  await open(page).focus();
  await page.keyboard.press('Tab');
  await expect(page.getByRole('button', { name: 'Sign out', exact: true })).toBeFocused();
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`has no axe violations in ${colorScheme}, asking, busy and failed`, async ({
    account,
    page,
  }) => {
    let release!: () => void;
    const held = new Promise<void>((resolve) => (release = resolve));
    await page.route('**/api/account/sessions/revoke-others', async (route) => {
      await held;
      await route.fulfill({ json: { signedOut: 1, sessions: [list[0]] } });
    });
    await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
    await page.goto('/account');
    await open(page).click();
    expect(await account.accessibilityIssues()).toEqual([]);
    await dialog(page).getByRole('button', { name: 'Sign them out' }).click();
    const busy = dialog(page).getByRole('button', { name: /Signing out/ });
    await expect(busy).toHaveAttribute('aria-busy', 'true', { timeout: 100 });
    await expect(busy).toContainText('…');
    expect(await page.evaluate(() => document.getAnimations().length)).toBe(0);
    expect(await account.accessibilityIssues()).toEqual([]);
    release();
    await expect(dialog(page)).toBeHidden();
    expect(await account.accessibilityIssues()).toEqual([]);
  });
}

test('keeps no device name or place in storage, the address or the title', async ({ page }) => {
  await page.goto('/account');
  await expect(open(page)).toBeVisible();
  const kept = await page.evaluate(
    () =>
      JSON.stringify(localStorage) +
      JSON.stringify(sessionStorage) +
      location.href +
      document.title +
      document.cookie,
  );
  for (const secret of ['Chrome on Mac', 'Safari on iPhone', 'Ottawa']) {
    expect(kept).not.toContain(secret);
  }
});

test('nothing asks for devices until My Account is opened, and then beside the account', async ({
  page,
}) => {
  const asked: string[] = [];
  page.on('request', (request) => {
    const path = new URL(request.url()).pathname;
    if (path.startsWith('/api/account')) asked.push(path);
  });
  await page.goto('/today');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await page.waitForLoadState('networkidle');
  expect(asked.filter((path) => /sessions|preferences|delivery/.test(path))).toEqual([]);
  // The account is never answered, so anything read now was not waiting for it.
  await page.route('**/api/account', () => new Promise(() => {}));
  asked.length = 0;
  await page.goto('/account');
  await expect
    .poll(() => asked.filter((path) => path !== '/api/account').sort())
    .toEqual(['/api/account/delivery', '/api/account/preferences', '/api/account/sessions']);
});

async function checkRing(page: Page, control: Locator) {
  await expect(control).toBeFocused();
  const { width, height } = await box(control);
  expect(Math.min(width, height)).toBeGreaterThanOrEqual(44);
  const ring = await measureFocusRing(page);
  expect(ring).not.toBeNull();
  expect(Object.keys(ring!.sides)).toHaveLength(4);
  for (const coverage of Object.values(ring!.sides)) {
    expect.soft(coverage, JSON.stringify(ring)).toBeGreaterThanOrEqual(90);
  }
}

for (const colorScheme of ['light', 'dark'] as const) {
  test.describe(`device keyboard in ${colorScheme}`, () => {
    test.use({ mocked: false, colorScheme, reducedMotion: 'reduce', deviceScaleFactor: 2 });
    test('each device action has a 3:1 ring on all four sides', async ({ page, account }) => {
      await page.route('**/api/account/sessions', (r) => r.fulfill({ status: 503 }), { times: 1 });
      await page.route('**/api/account/sessions/revoke-others', (r) => r.fulfill({ status: 503 }));
      await page.goto('/account');
      const retry = section(page).getByRole('button', { name: 'Try again' });
      await expect(retry).toBeVisible();
      expect(await account.accessibilityIssues()).toEqual([]);
      await heading(page).focus();
      await page.keyboard.press('Tab');
      await checkRing(page, retry);
      await page.keyboard.press('Enter');
      await expect(open(page)).toBeVisible();
      await page.keyboard.press('Tab');
      await checkRing(page, open(page));
      await page.keyboard.press('Enter');
      const cancel = dialog(page).getByRole('button', { name: 'Cancel' });
      const confirm = dialog(page).getByRole('button', { name: 'Sign them out' });
      await checkRing(page, cancel);
      await page.keyboard.press('Shift+Tab');
      await checkRing(page, dialog(page).getByRole('button', { name: 'Close' }));
      await page.keyboard.press('Tab');
      await page.keyboard.press('Tab');
      await checkRing(page, confirm);
      await page.keyboard.press('Enter');
      await expect(dialog(page).getByRole('alert')).toContainText('Couldn’t sign them out.');
      await checkRing(page, confirm);
      expect(await account.accessibilityIssues()).toEqual([]);
      await page.keyboard.press('Escape');
      await checkRing(page, open(page));
    });
  });
}
