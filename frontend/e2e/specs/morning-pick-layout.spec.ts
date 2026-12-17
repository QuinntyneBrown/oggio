// Acceptance Test
// Traces to: L2-195, L2-196
// Description: Your morning pick keeps its place and order on every screen, passes axe in both themes, and costs nothing until My Account is opened.
import { pushBrowser } from '../fixtures/push-browser';
import { measureFocusRing } from '../fixtures/focus-ring';
import type { Page } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

async function delivered(page: Page) {
  await page.route('**/api/account/delivery', (route) =>
    route.fulfill({ json: { email: true, pushKey: null } }),
  );
  await page.route('**/api/account/preferences', async (route) => {
    if (route.request().method() === 'PATCH') return route.fulfill({ status: 204 });
    await route.fulfill({
      json: { emailPick: true, emailTime: '07:00', weeklyLookAhead: false },
    });
  });
}

const section = (page: Page) => page.getByRole('region', { name: 'Your morning pick' });
const email = (page: Page) => page.getByRole('switch', { name: 'Email me today’s pick' });
const week = (page: Page) => page.getByRole('switch', { name: 'Sunday look-ahead' });
const time = (page: Page) => page.getByRole('combobox', { name: 'Email time' });

test.beforeEach(async ({ account, page }) => {
  await signedIn(page, account && maya);
  await delivered(page);
});

test('on a phone the time sits under its text and the switch stays right', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 780 });
  await page.goto('/account');
  const hint = (await section(page).locator('#pref-email-hint').boundingBox())!;
  const select = (await time(page).boundingBox())!;
  // The whole label is the target; the drawn switch is shorter.
  const toggle = (await email(page).locator('..').boundingBox())!;
  expect(select.y).toBeGreaterThanOrEqual(hint.y + hint.height);
  expect(Math.round(select.x)).toBe(Math.round(hint.x));
  expect(toggle.x).toBeGreaterThan(hint.x + hint.width);
  expect(Math.min(toggle.width, toggle.height, select.height)).toBeGreaterThanOrEqual(44);
  const edge = (await section(page).getByRole('list').boundingBox())!;
  const drawn = (await email(page).boundingBox())!;
  expect(Math.abs(drawn.x + drawn.width - (edge.x + edge.width))).toBeLessThanOrEqual(1);
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBe(0);
});

for (const [width, padding] of [
  [700, '12px'],
  [1280, '16px'],
] as const) {
  test(`at ${width} px the time sits between the text and the switch`, async ({ page }) => {
    await page.setViewportSize({ width, height: 900 });
    await page.goto('/account');
    const select = (await time(page).boundingBox())!;
    const toggle = (await email(page).boundingBox())!;
    const hint = (await section(page).locator('#pref-email-hint').boundingBox())!;
    expect(select.x).toBeGreaterThan(hint.x + hint.width - 1);
    expect(toggle.x).toBeGreaterThan(select.x + select.width);
    await expect(section(page).getByRole('listitem').first()).toHaveCSS('padding-top', padding);
    const lines = await section(page)
      .locator('.morning__hint')
      .evaluateAll((all) =>
        all.map((e) => e.clientHeight / parseFloat(getComputedStyle(e).lineHeight)),
      );
    expect(Math.max(...lines)).toBeLessThanOrEqual(2.1);
  });
}

test('Tab goes time, switch, next row; keys change both and focus stays', async ({ page }) => {
  await page.goto('/account');
  await time(page).focus();
  await page.keyboard.press('Tab');
  await expect(email(page)).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(week(page)).toBeFocused();
  await page.keyboard.press('Space');
  await expect(week(page)).toBeChecked();
  await expect(page.getByRole('status').filter({ hasText: 'Saved.' })).toBeVisible();
  await expect(week(page)).toBeFocused();
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`has no axe violations in ${colorScheme}`, async ({ account, page }) => {
    await page.emulateMedia({ colorScheme });
    await page.goto('/account');
    await expect(email(page)).toBeChecked();
    expect(await account.accessibilityIssues()).toEqual([]);
  });
}

test('preferences are read once, and nobody elsewhere pays for them', async ({ page }) => {
  const asked: string[] = [];
  page.on('request', (request) => {
    const path = new URL(request.url()).pathname;
    if (/preferences|delivery|push-worker|push-subscription/.test(path)) asked.push(path);
  });
  await page.goto('/today');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await page.waitForLoadState('networkidle');
  expect(asked).toEqual([]);
  await page.goto('/account');
  await expect(email(page)).toBeVisible();
  expect(asked.filter((path) => path.endsWith('preferences'))).toHaveLength(1);
});

for (const colorScheme of ['light', 'dark'] as const) {
  test.describe(`morning keyboard in ${colorScheme}`, () => {
    test.use({ colorScheme, reducedMotion: 'reduce', deviceScaleFactor: 2 });
    test('each control has a visible 3:1 ring on all four sides', async ({ page, account }) => {
      await pushBrowser(page);
      await page.route('**/api/account/delivery', (route) =>
        route.fulfill({ json: { email: true, pushKey: 'B'.repeat(87) } }),
      );
      await account.open();
      await expect(email(page)).toBeChecked();
      await time(page).focus();
      await page.keyboard.press('Shift+Tab');
      for (const control of [time(page), email(page), account.notifications, week(page)]) {
        await page.keyboard.press('Tab');
        await expect(control).toBeFocused();
        const ring = await measureFocusRing(page);
        expect(ring).not.toBeNull();
        expect(Object.keys(ring!.sides)).toHaveLength(4);
        for (const coverage of Object.values(ring!.sides)) {
          expect(coverage, JSON.stringify(ring)).toBeGreaterThanOrEqual(90);
        }
      }
    });
  });
}
