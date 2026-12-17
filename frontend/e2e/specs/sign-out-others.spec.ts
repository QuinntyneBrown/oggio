// Acceptance Test
// Traces to: L2-202, L2-203, L2-197
// Description: Signing the other devices out asks first, names them, waits, and says whether it happened without ever claiming more than the server did.
import type { Page, Route } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

const device = (name: string, current = false) => ({
  name,
  kind: 'computer',
  place: 'Ottawa',
  lastActiveAt: '2026-06-02T12:00:00Z',
  current,
});
const here = device('Chrome on Mac', true);

async function devices(page: Page, ...others: string[]) {
  await page.route('**/api/account/sessions', (route) =>
    route.fulfill({ json: { sessions: [here, ...others.map((name) => device(name))] } }),
  );
}

/** Answers the revoke call; returns how often it was made. */
async function revoke(page: Page, answer: (route: Route) => unknown) {
  const calls: (string | null)[] = [];
  await page.route('**/api/account/sessions/revoke-others', (route) => {
    calls.push(route.request().postData());
    return answer(route);
  });
  return calls;
}

const done = (route: Route) => route.fulfill({ json: { signedOut: 2, sessions: [here] } });
const open = (page: Page) => page.getByRole('button', { name: 'Sign out of other devices' });
const dialog = (page: Page) =>
  page.getByRole('alertdialog', { name: 'Sign out of your other devices?' });
const confirm = (page: Page) =>
  dialog(page).getByRole('button', { name: /^Sign(ing)? (them )?out/ });
const heading = (page: Page) => page.getByRole('heading', { name: 'Signed in on' });
const line = (names: string) =>
  `${names} will need to sign in with Google again. You stay signed in here.`;

test.beforeEach(async ({ account, page }) => {
  await signedIn(page, account && maya);
});

for (const [others, names] of [
  [['Safari on iPhone'], 'Safari on iPhone'],
  [['Safari on iPhone', 'Chrome on Android'], 'Safari on iPhone and Chrome on Android'],
  [
    ['Safari on iPhone', 'Chrome on Android', 'Edge on Windows'],
    'Safari on iPhone, Chrome on Android and Edge on Windows',
  ],
  [['Chrome on Android', 'Chrome on Android'], 'Chrome on Android (2)'],
  [
    [
      'Safari on iPad',
      'Safari on iPhone',
      'Edge on Windows',
      'Firefox on Linux',
      'Edge on Windows',
    ],
    'Safari on iPad, Safari on iPhone and 3 more',
  ],
] as const) {
  test(`the question names "${names}"`, async ({ page }) => {
    await devices(page, ...others);
    await page.goto('/account');
    await open(page).click();
    await expect(dialog(page)).toHaveAccessibleDescription(line(names));
  });
}

test('it opens on Cancel and every way of leaving sends nothing', async ({ account, page }) => {
  await devices(page, 'Safari on iPhone');
  const calls = await revoke(page, done);
  await page.goto('/account');
  for (const leave of [
    () => page.keyboard.press('Escape'),
    () => dialog(page).getByRole('button', { name: 'Cancel' }).click(),
    () => dialog(page).getByRole('button', { name: 'Close' }).click(),
    () => page.mouse.click(5, 5),
  ]) {
    await open(page).click();
    await expect(dialog(page).getByRole('button', { name: 'Cancel' })).toBeFocused();
    expect(await account.accessibilityIssues()).toEqual([]);
    await leave();
    await expect(dialog(page)).toBeHidden();
    await expect(open(page)).toBeFocused();
  }
  expect(calls).toEqual([]);
});

test('confirming waits, then leaves only this device and says so', async ({ page }) => {
  await devices(page, 'Safari on iPhone', 'Chrome on Android');
  let release!: () => void;
  const held = new Promise<void>((resolve) => (release = resolve));
  const calls = await revoke(page, async (route) => {
    await held;
    await done(route);
  });
  await page.goto('/account');
  await open(page).click();
  await confirm(page).click();
  await expect(confirm(page)).toHaveText(/Signing out…/);
  await expect(confirm(page)).toHaveAccessibleName('Signing out…');
  await expect(confirm(page)).toHaveAttribute('aria-busy', 'true');
  await expect(confirm(page)).toBeFocused();
  await expect(dialog(page).getByRole('button', { name: 'Cancel' })).toBeDisabled();
  await expect(dialog(page).getByRole('button', { name: 'Close' })).toBeDisabled();
  await expect(dialog(page).getByRole('status')).toHaveText('Signing out');
  await page.keyboard.press('Escape');
  await expect(dialog(page)).toBeVisible();
  // A live region behind an open dialog can be silent or interrupted by focus restoration.
  // Start watching before the answer arrives.
  const announcement = await page.evaluateHandle(() => ({
    focus: new Promise<string>((resolve) => {
      const observer = new MutationObserver(() => {
        const result = document.querySelector('og-devices og-account-messages [role="status"]');
        if (!result?.textContent?.includes('Signed out of your other devices.')) return;
        observer.disconnect();
        resolve(document.activeElement?.id ?? '');
      });
      observer.observe(document.body, { subtree: true, childList: true, characterData: true });
    }),
  }));
  release();
  await expect(dialog(page)).toBeHidden();
  expect(await announcement.evaluate(({ focus }) => focus)).toBe('account-devices');
  await expect(
    page.getByRole('region', { name: 'Signed in on' }).getByRole('listitem'),
  ).toHaveCount(1);
  await expect(open(page)).toHaveCount(0);
  await expect(heading(page)).toBeFocused();
  const said = page.getByRole('status').filter({ hasText: 'Signed out of your other devices.' });
  await expect(said).toHaveCount(1);
  await expect(said.getByRole('button', { name: 'OK' })).toBeVisible();
  expect(calls).toEqual([null]);
});

test('a device that remains is still shown, with the button', async ({ page }) => {
  await devices(page, 'Safari on iPhone');
  await revoke(page, (route) =>
    route.fulfill({ json: { signedOut: 1, sessions: [here, device('Edge on Windows')] } }),
  );
  await page.goto('/account');
  await open(page).click();
  await confirm(page).click();
  await expect(dialog(page)).toBeHidden();
  await expect(page.getByText('Edge on Windows', { exact: true })).toBeVisible();
  await expect(open(page)).toBeVisible();
});

test.describe('refused or ended', () => {
  test.use({ mocked: false });

  for (const status of [503, 429]) {
    test(`a ${status} keeps the question open and changes nothing`, async ({ page }) => {
      await devices(page, 'Safari on iPhone');
      await revoke(page, (route) => route.fulfill({ status }));
      await page.goto('/account');
      await open(page).click();
      await confirm(page).click();
      const alert = dialog(page).getByRole('alert');
      await expect(alert).toHaveCount(1);
      await expect(alert).toContainText('Couldn’t sign them out. Please try again.');
      await expect(alert).toContainText('They may still be signed in.');
      await expect(confirm(page)).toBeFocused();
      await dialog(page).getByRole('button', { name: 'Cancel' }).click();
      await expect(page.getByText('Safari on iPhone', { exact: true })).toBeVisible();
      await expect(page.getByText('Signed out of your other devices.')).toHaveCount(0);
      await open(page).click();
      await expect(dialog(page).getByRole('alert')).toHaveCount(0);
    });
  }

  test('an ended session goes to sign in', async ({ page }) => {
    await devices(page, 'Safari on iPhone');
    await revoke(page, (route) => route.fulfill({ status: 401 }));
    await page.goto('/account');
    await open(page).click();
    await confirm(page).click();
    await expect(page).toHaveURL(/\/sign-in\?return=%2Faccount$/);
  });
});
