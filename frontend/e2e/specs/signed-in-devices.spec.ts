// Acceptance Test
// Traces to: L2-197, L2-198, L2-199, L2-206
// Description: My Account lists where the family is signed in, words each last use, and recovers from a slow or failed read without losing the page.
import type { Page, Route } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

const now = new Date('2026-06-15T16:00:00Z');
const ago = (minutes: number) => new Date(+now - minutes * 60_000).toISOString();
const device = (name: string, minutes: number, more: object = {}) => ({
  name,
  kind: 'computer',
  place: 'Ottawa',
  lastActiveAt: ago(minutes),
  current: false,
  ...more,
});

async function sessions(page: Page, list: object[]) {
  await page.route('**/api/account/sessions', (route) =>
    route.fulfill({ json: { sessions: list } }),
  );
}

const section = (page: Page) => page.getByRole('region', { name: 'Signed in on' });
const rows = (page: Page) => section(page).getByRole('listitem');

test.beforeEach(async ({ account, page }) => {
  await signedIn(page, account && maya);
  await page.clock.setFixedTime(now);
});

test('this device is first and tagged, and no row acts on its own', async ({ account, page }) => {
  await sessions(page, [
    device('Chrome on Mac', 300, { current: true }),
    device('Safari on iPhone', 120, { kind: 'phone' }),
    device('Unknown device', 3 * 1440, { place: null }),
  ]);
  await page.goto('/account');
  await expect(rows(page)).toHaveText([
    /Chrome on Mac\s*Ottawa · Active now\s*This device/,
    /Safari on iPhone\s*Ottawa · 2 hours ago/,
    /^\s*Unknown device\s*3 days ago\s*$/,
  ]);
  // One action for the others together; no row has a button or link of its own.
  await expect(section(page).getByRole('list').getByRole('button')).toHaveCount(0);
  await expect(section(page).getByRole('list').getByRole('link')).toHaveCount(0);
  await expect(section(page).getByRole('button')).toHaveText(['Sign out of other devices']);
  await expect(rows(page).first().locator('time')).toHaveAttribute('datetime', ago(300));
  expect(await account.accessibilityIssues()).toEqual([]);
});

test('each last use is worded at its boundary', async ({ page }) => {
  const cases: [number, string][] = [
    [-10, 'Active now'],
    [4, 'Active now'],
    [5, '5 minutes ago'],
    [59, '59 minutes ago'],
    [60, '1 hour ago'],
    [119, '1 hour ago'],
    [1439, '23 hours ago'],
    [1440, '1 day ago'],
    [29 * 1440 + 60, '29 days ago'],
  ];
  await sessions(page, [
    device('This one', 0, { current: true }),
    ...cases.map(([minutes], i) => device('Device ' + i, minutes)),
  ]);
  await page.goto('/account');
  await expect(rows(page).locator('time')).toHaveText([
    'Active now',
    ...cases.map(([, text]) => text),
  ]);
});

test('same-name devices keep their own accessible place, time and tag', async ({
  account,
  page,
}) => {
  const name = 'Samsung Internet on a very long device name';
  await page.setViewportSize({ width: 320, height: 700 });
  await sessions(page, [
    device(name, 0, { kind: 'phone', current: true }),
    device(name, 60, { kind: 'phone', place: 'Gatineau' }),
    device('Unknown device', 120, { place: null }),
  ]);
  await page.goto(account.path);
  const devices = account.signedInDevices;
  await expect(devices).toHaveCount(3);
  await expect(devices.first()).toHaveAccessibleName(name + ', Ottawa, Active now, This device');
  await expect(devices.nth(1)).toHaveAccessibleName(name + ', Gatineau, 1 hour ago');
  await expect(devices.last()).toHaveAccessibleName('Unknown device, 2 hours ago');
  for (const row of await devices.all()) {
    const tile = row.locator('.device__tile');
    await expect(tile).toHaveAttribute('aria-hidden', 'true');
    await expect(tile).toHaveCSS('width', '40px');
    await expect(tile).toHaveCSS('height', '40px');
    await expect(row.locator('.device__name')).toHaveCSS('text-overflow', 'ellipsis');
    await expect(row.locator('.device__line')).toHaveCSS('white-space', 'nowrap');
  }
  expect(await account.accessibilityIssues()).toEqual([]);
});

test('a long name is cut on one line and does not widen a phone', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 700 });
  await sessions(page, [
    device('Samsung Internet on a very long device name', 0, { current: true }),
  ]);
  await page.goto('/account');
  await expect(rows(page)).toContainText('Samsung Internet on a very long device name');
  expect(
    await page.evaluate(() => document.documentElement.scrollWidth - innerWidth),
  ).toBeLessThanOrEqual(0);
});

test('a slow read shows one quiet row and a status, then the list', async ({ page }) => {
  let answer!: () => void;
  const held = new Promise<void>((resolve) => (answer = resolve));
  await page.route('**/api/account/sessions', async (route) => {
    await held;
    await route.fulfill({ json: { sessions: [device('Chrome on Mac', 0, { current: true })] } });
  });
  await page.goto('/account');
  await expect(section(page).getByRole('status')).toHaveText('Loading your devices…');
  await expect(section(page).locator('og-skeleton').first()).toBeVisible();
  answer();
  await expect(rows(page)).toHaveCount(1);
});

for (const [name, fail] of [
  ['a server error', (route: Route) => route.fulfill({ status: 500 })],
  ['no connection', (route: Route) => route.abort('internetdisconnected')],
  ['a list without this device', (route: Route) => route.fulfill({ json: { sessions: [] } })],
] as const) {
  test.describe(name, () => {
    test.use({ mocked: false });
    test('leaves the rest of the page and can be tried again', async ({ page }) => {
      let working = false;
      await page.route('**/api/account/sessions', (route) =>
        working
          ? route.fulfill({
              json: { sessions: [device('Chrome on Mac', 0, { current: true })] },
            })
          : fail(route),
      );
      await page.goto('/account');
      const alert = section(page).getByRole('alert');
      await expect(alert).toContainText('Couldn’t load your devices.');
      await expect(alert).toContainText('The rest of your account is fine.');
      await expect(page.getByRole('button', { name: 'Sign out', exact: true })).toBeEnabled();
      working = true;
      await section(page).getByRole('button', { name: 'Try again' }).click();
      await expect(rows(page)).toHaveCount(1);
      await expect(section(page).getByRole('heading', { name: 'Signed in on' })).toBeFocused();
    });
  });
}

test('the skeleton stays hidden for the first 200 ms', async ({ page }) => {
  await page.clock.install({ time: now });
  await page.route('**/api/account/sessions', () => new Promise(() => {}));
  await page.goto('/account');
  const quiet = section(page).locator('.device--quiet');
  await expect(quiet).toBeAttached();
  await page.clock.runFor(250);
  await expect(quiet).toHaveCount(0);
});

test.describe('an ended session', () => {
  test.use({ mocked: false });
  test('goes to sign in once', async ({ page }) => {
    await page.route('**/api/account/sessions', (route) => route.fulfill({ status: 401 }));
    await page.goto('/account');
    await expect(page).toHaveURL(/\/sign-in\?return=%2Faccount$/);
  });
});

test('nothing moves when the list replaces the waiting row', async ({ page }) => {
  let answer!: () => void;
  const held = new Promise<void>((resolve) => (answer = resolve));
  await page.route('**/api/account/sessions', async (route) => {
    await held;
    await route.fulfill({ json: { sessions: [device('Chrome on Mac', 0, { current: true })] } });
  });
  await page.goto('/account');
  await expect(section(page).locator('og-skeleton').first()).toBeVisible();
  const height = async () => (await section(page).boundingBox())!.height;
  const before = await height();
  answer();
  await expect(rows(page)).toHaveCount(1);
  expect(await height()).toBeCloseTo(before, 0);
});
