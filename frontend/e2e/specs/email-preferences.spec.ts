// Acceptance Test
// Traces to: L2-187, L2-195
// Description: Each email choice in My Account saves at once, says "Saved." only after the server answers and goes back with a message when it cannot.
import type { Page, Route } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

interface Preferences {
  email: boolean;
  emailPick: boolean;
  emailTime: string;
  weeklyLookAhead: boolean;
}

/** A server that remembers the choices. `answer` replaces the reply to a change. */
async function preferences(
  page: Page,
  start: Partial<Preferences> = {},
  answer?: (route: Route) => Promise<void> | void,
) {
  const saved: Preferences = {
    email: true,
    emailPick: false,
    emailTime: '07:00',
    weeklyLookAhead: false,
    ...start,
  };
  const changes: unknown[] = [];
  await page.route('**/api/account/delivery', (route) =>
    route.fulfill({ json: { email: saved.email, pushKey: null } }),
  );
  await page.route('**/api/account/preferences', async (route) => {
    const { emailPick, emailTime, weeklyLookAhead } = saved;
    const choices = { emailPick, emailTime, weeklyLookAhead };
    if (route.request().method() === 'GET') return route.fulfill({ json: choices });
    changes.push(route.request().postDataJSON());
    if (answer) return answer(route);
    Object.assign(saved, route.request().postDataJSON());
    await route.fulfill({ status: 204 });
  });
  return { saved, changes };
}

const morning = (page: Page) => page.getByRole('region', { name: 'Your morning pick' });
const email = (page: Page) => page.getByRole('switch', { name: 'Email me today’s pick' });
const week = (page: Page) => page.getByRole('switch', { name: 'Sunday look-ahead' });
const time = (page: Page) => page.getByRole('combobox', { name: 'Email time' });
const saved = (page: Page) => page.getByRole('status').filter({ hasText: 'Saved.' });
const failure = 'Couldn’t save that. It’s back the way it was.';

// The account fixture brings the mocked household, so the app’s tabs surround My Account.
test.beforeEach(async ({ account, page }) => {
  await signedIn(page, account && maya);
});

test('a switch keeps its new position, waits alone and says Saved only after the answer', async ({
  page,
}) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  let release!: () => void;
  const held = new Promise<void>((resolve) => (release = resolve));
  const server = await preferences(page, {}, async (route) => {
    if (route.request().postDataJSON().emailPick !== undefined) await held;
    await route.fulfill({ status: 204 });
  });
  await page.goto('/account');
  await expect(email(page)).not.toBeChecked();
  await expect(email(page)).toHaveAccessibleDescription(
    'Off — you’ll see picks when you open Oggio',
  );
  await email(page).check();
  await expect(email(page)).toBeChecked();
  await expect(email(page)).toBeDisabled();
  await expect(email(page)).toHaveAttribute('aria-busy', 'true');
  const progress = page.getByText('Busy', { exact: true });
  await expect(progress).toHaveAttribute('aria-live', 'polite');
  await expect(email(page)).toHaveCSS('transition-duration', '0s');
  await expect(page.locator('.morning__hint .waiting:visible')).toHaveText('…');
  await expect(page.locator('.morning__hint .waiting:visible')).toHaveCSS('animation-name', 'none');
  await expect(saved(page)).toHaveCount(0);
  // The other row saves on its own meanwhile.
  await week(page).check();
  await expect(saved(page)).toHaveCount(1);
  release();
  await expect(saved(page)).toHaveCount(2);
  await expect(email(page)).toBeEnabled();
  await expect(email(page)).not.toHaveAttribute('aria-busy', 'true');
  await expect(progress).toHaveCount(0);
  await expect(email(page)).toHaveAccessibleDescription(`Every morning at 07:00, to ${maya.email}`);
  expect(server.changes).toEqual([{ emailPick: true }, { weeklyLookAhead: true }]);
});

test('a chosen time is saved, and each message closes by itself or with OK', async ({ page }) => {
  const server = await preferences(page, { emailPick: true });
  await page.clock.install();
  await page.goto('/account');
  await time(page).selectOption('08:00');
  await expect(saved(page)).toHaveCount(1);
  await week(page).check();
  await expect(saved(page)).toHaveCount(2);
  // The newest is at the bottom.
  const boxes = await saved(page).evaluateAll((all) =>
    all.map((one) => one.getBoundingClientRect().top),
  );
  expect(boxes[1]).toBeGreaterThan(boxes[0]);
  await saved(page).last().getByRole('button', { name: 'OK' }).click();
  await expect(saved(page)).toHaveCount(1);
  await page.mouse.move(0, 0);
  await page.clock.runFor(4600);
  await expect(saved(page)).toHaveCount(0);
  expect(server.changes).toEqual([{ emailTime: '08:00' }, { weeklyLookAhead: true }]);
});

test.describe('when the server refuses a change', () => {
  // The refusal is the point, so the shared mock's console check does not apply.
  test.use({ mocked: false });

  for (const status of [500, 429, 400]) {
    test(`after a ${status} the row goes back and the alert stays until dismissed`, async ({
      page,
    }) => {
      await preferences(page, {}, (route) => route.fulfill({ status, json: {} }));
      await page.clock.install();
      await page.goto('/account');
      // The row may go back before a check could see it on.
      await email(page).click();
      const alert = page.getByRole('alert');
      await expect(alert).toContainText(failure);
      await expect(alert.locator('og-icon svg').first()).toBeVisible();
      await expect(email(page)).not.toBeChecked();
      await expect(email(page)).toBeEnabled();
      await expect(saved(page)).toHaveCount(0);
      await page.clock.runFor(30_000);
      await expect(alert).toHaveCount(1);
      await alert.getByRole('button', { name: 'Dismiss' }).click();
      await expect(alert).toHaveCount(0);
    });
  }

  test('a change refused as signed out goes to sign in once', async ({ page }) => {
    await preferences(page, {}, (route) => route.fulfill({ status: 401, json: {} }));
    await page.goto('/account');
    await page.route('**/api/account', (route) => route.fulfill({ status: 401, json: {} }));
    // The page leaves before a check could see the switch on.
    await email(page).click();
    await expect(page).toHaveURL('/sign-in?return=%2Faccount');
    await expect(page.getByText(failure)).toHaveCount(0);
  });
});

test('a change with no answer is given up after ten seconds', async ({ page }) => {
  await preferences(page, { weeklyLookAhead: true }, () => new Promise<void>(() => {}));
  await page.clock.install();
  await page.goto('/account');
  await week(page).uncheck();
  await page.clock.runFor(9000);
  await expect(week(page)).toBeDisabled();
  await page.clock.runFor(1500);
  await expect(page.getByRole('alert')).toContainText(failure);
  await expect(week(page)).toBeChecked();
});

test('coming back reads the server’s answer, not what was on screen', async ({ page }) => {
  const server = await preferences(page, {}, () => new Promise<void>(() => {}));
  await page.goto('/account');
  await email(page).check();
  await page.getByRole('link', { name: 'Today' }).first().click();
  await expect(page).toHaveURL('/today');
  server.saved.weeklyLookAhead = true;
  await page.goBack();
  await expect(week(page)).toBeChecked();
  await expect(email(page)).not.toBeChecked();
  await expect(email(page)).toBeEnabled();
});

test('the section is not shown while email is not delivered', async ({ page }) => {
  const server = await preferences(page, { email: false });
  const read = page.waitForResponse('**/api/account/preferences');
  await page.goto('/account');
  await read;
  await expect(page.getByRole('region', { name: 'Sign-in' })).toBeVisible();
  await expect(morning(page)).toHaveCount(0);
  expect(server.changes).toEqual([]);
});

for (const [width, height] of [
  [390, 844],
  [1280, 800],
] as const) {
  test(`at ${width} px the message sits clear of the edges`, async ({ page }) => {
    await preferences(page);
    await page.setViewportSize({ width, height });
    await page.goto('/account');
    await week(page).check();
    await expect(saved(page)).toBeVisible();
    await expect
      .poll(async () => {
        const box = (await saved(page).boundingBox())!;
        return Math.round(height - box.y - box.height);
      })
      .toBe(width < 768 ? 96 : 32);
    const box = (await saved(page).boundingBox())!;
    expect(box.width).toBeLessThanOrEqual(448);
    // From MD it is at the bottom right.
    if (width >= 768) expect(width - box.x - box.width).toBeLessThan(box.x);
  });
}

test('with reduced motion the thumb does not animate', async ({ page }) => {
  await preferences(page);
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/account');
  const duration = await email(page).evaluate(
    (input) => getComputedStyle(input, '::before').transitionDuration,
  );
  expect(parseFloat(duration)).toBeLessThanOrEqual(0.001);
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`the section passes axe and works by keyboard in the ${colorScheme} theme`, async ({
    account,
    page,
  }) => {
    await preferences(page, { emailPick: true });
    await page.emulateMedia({ colorScheme });
    await page.setViewportSize({ width: 320, height: 800 });
    await page.goto('/account');
    await email(page).focus();
    await page.keyboard.press('Space');
    await expect(email(page)).not.toBeChecked();
    await expect(saved(page)).toBeVisible();
    await expect(time(page)).toHaveCount(0);
    expect(await account.accessibilityIssues()).toEqual([]);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
      320,
    );
  });
}

// L2-183, L2-184: the email row's own hint and time.
test('the time select shows before the switch only while the email is on', async ({ page }) => {
  await preferences(page, { emailPick: true, emailTime: '07:30' });
  await page.goto('/account');
  await expect(email(page)).toHaveAccessibleDescription(`Every morning at 07:30, to ${maya.email}`);
  await expect(time(page).locator('option')).toHaveText([
    '06:30',
    '07:00',
    '07:30',
    '08:00',
    '09:00',
  ]);
  const select = (await time(page).boundingBox())!;
  expect(select.height).toBeGreaterThanOrEqual(44);
  expect(select.x + select.width).toBeLessThanOrEqual((await email(page).boundingBox())!.x);
  await email(page).uncheck();
  await expect(time(page)).toHaveCount(0);
  await expect(email(page)).toHaveAccessibleDescription(
    'Off — you’ll see picks when you open Oggio',
  );
  // Only Google's address is ever used, so there is nowhere to type another.
  await expect(morning(page).getByRole('textbox')).toHaveCount(0);
});

test('the hint follows a new time before the answer arrives', async ({ page }) => {
  await preferences(page, { emailPick: true }, () => new Promise<void>(() => {}));
  await page.goto('/account');
  await time(page).selectOption('09:00');
  await expect(email(page)).toHaveAccessibleDescription(`Every morning at 09:00, to ${maya.email}`);
});

// L2-186 criterion 1: the hint never changes and there is no time to choose.
for (const weeklyLookAhead of [false, true]) {
  test(`the look-ahead hint reads the same when it is ${weeklyLookAhead ? 'on' : 'off'}`, async ({
    page,
  }) => {
    await preferences(page, { weeklyLookAhead });
    await page.goto('/account');
    await expect(page.getByText('The week’s best bets, Sunday at 18:00')).toBeVisible();
    const row = page.getByRole('listitem').filter({ hasText: 'Sunday at 18:00' });
    await expect(row.getByRole('combobox')).toHaveCount(0);
  });
}
