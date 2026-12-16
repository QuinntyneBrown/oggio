// Acceptance Test
// Traces to: L2-169, L2-178, L2-179
// Description: The assembled My Account keeps its sections in order at every width, raises Your data beside them on wide screens and stands still under reduced motion.
import type { Page } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

const sections = ['Sign-in', 'Your morning pick', 'Signed in on', 'Sign out', 'Your data'];

async function family(page: Page, account = maya) {
  await signedIn(page, account);
  await page.route('**/api/account/preferences', (route) =>
    route.fulfill({ json: { emailPick: false, emailTime: '07:00', weeklyLookAhead: false } }),
  );
  await page.route('**/api/account/delivery', (route) =>
    route.fulfill({ json: { email: true, pushKey: 'BIn_fictional-key' } }),
  );
}

const region = (page: Page, name: string) => page.getByRole('region', { name, exact: true });
const box = async (page: Page, name: string) => (await region(page, name).boundingBox())!;

test('below large screens the five sections read in one column', async ({ account, page }) => {
  await family(page, account && maya);
  await page.setViewportSize({ width: 800, height: 900 });
  await page.goto('/account');
  await expect(page.getByRole('heading', { level: 2 })).toHaveText(sections);
  const boxes = await Promise.all(sections.map((name) => box(page, name)));
  for (let i = 1; i < boxes.length; i++) {
    expect(boxes[i].y, sections[i]).toBeGreaterThanOrEqual(boxes[i - 1].y + boxes[i - 1].height);
    expect(Math.round(boxes[i].x), sections[i]).toBe(Math.round(boxes[0].x));
  }
});

for (const [width, padding] of [
  [1100, '24px'],
  [1280, '32px'],
] as const) {
  test(`at ${width} px Sign out and Your data form the side column`, async ({ account, page }) => {
    await family(page, account && maya);
    await page.setViewportSize({ width, height: 900 });
    await page.goto('/account');
    await expect(region(page, 'Your morning pick')).toBeVisible();
    const main = await box(page, 'Sign-in');
    for (const name of ['Sign out', 'Your data']) {
      expect((await box(page, name)).x, name).toBeGreaterThan(main.x + main.width);
    }
    const panel = page.locator('og-your-data');
    await expect(panel).toHaveCSS('padding-left', padding);
    await expect(panel).toHaveCSS('border-top-left-radius', '24px');
    await expect(panel).not.toHaveCSS('background-color', 'rgba(0, 0, 0, 0)');
  });
}

test('a long name wraps on two lines beside an unchanged avatar', async ({ account, page }) => {
  await family(page, {
    ...(account && maya),
    name: 'Anastasia Fontaine-Rossi',
  });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto('/account');
  const title = page.getByRole('heading', { level: 1 });
  await expect(title).toContainText('Anastasia');
  const lines = await title.evaluate(
    (node) => node.getBoundingClientRect().height / parseFloat(getComputedStyle(node).lineHeight),
  );
  expect(Math.round(lines)).toBeLessThanOrEqual(2);
  expect((await page.locator('header.account-header .account-avatar').boundingBox())!.width).toBe(
    72,
  );
});

test('under reduced motion nothing on the page animates', async ({ account, page }) => {
  await family(page, account && maya);
  let release!: () => void;
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route('**/api/account/sessions', async (route) => {
    await held;
    await route.fulfill({ json: { sessions: [] } });
  });
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/account');
  await expect(region(page, 'Signed in on').getByRole('status')).toBeAttached();
  await page.waitForTimeout(300);
  expect(await page.evaluate(() => document.getAnimations().length)).toBe(0);
  release();
});

test('arriving from the header avatar puts focus on the name', async ({ account, page }) => {
  await family(page, account && maya);
  await page.goto('/today');
  await page.getByRole('link', { name: 'My account' }).click();
  await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
  await expect(page).toHaveTitle('My account · Oggio');
});

const rows = ['Email me today’s pick', 'Notifications on this device', 'Sunday look-ahead'];

// L2-182.
test('a new account finds three named and described switches, all off', async ({
  account,
  page,
}) => {
  await family(page, account && maya);
  await page.goto('/account');
  const switches = region(page, 'Your morning pick').getByRole('switch');
  await expect(switches).toHaveCount(3);
  for (const [i, name] of rows.entries()) {
    await expect(switches.nth(i)).toHaveAccessibleName(name);
    await expect(switches.nth(i)).toHaveAccessibleDescription(/\S/);
    await expect(switches.nth(i)).not.toBeChecked();
  }
});

test('no switch is shown before the server has answered', async ({ account, page }) => {
  await family(page, account && maya);
  await page.route('**/api/account/preferences', () => new Promise(() => {}));
  await page.goto('/account');
  await expect(region(page, 'Your morning pick')).toBeVisible();
  await expect(region(page, 'Your morning pick').getByRole('switch')).toHaveCount(0);
  await expect(region(page, 'Your morning pick').locator('og-skeleton')).toHaveCount(6);
  await expect(region(page, 'Your morning pick').getByRole('status')).toHaveText(
    'Loading your settings…',
  );
});

// L2-179 criteria 1, 8 and 9.
for (const colorScheme of ['light', 'dark'] as const) {
  test(`signing out under reduced motion stands still, sends once and passes axe in ${colorScheme}`, async ({
    account,
    page,
  }) => {
    await family(page, account && maya);
    let calls = 0;
    await page.route('**/api/auth/sign-out', () => void calls++);
    await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
    await page.goto('/account');
    const button = region(page, 'Sign out').getByRole('button');
    await button.focus();
    await page.keyboard.press('Space');
    await page.keyboard.press('Enter');
    await expect(button).toHaveAttribute('aria-busy', 'true');
    await expect(button).toContainText('…Signing out…');
    await expect(button.locator('.account__spinner')).toBeHidden();
    expect(calls).toBe(1);
    expect(await page.evaluate(() => document.getAnimations().length)).toBe(0);
    const { default: AxeBuilder } = await import('@axe-core/playwright');
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
  });
}
