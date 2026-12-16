// Acceptance Test
// Traces to: L2-210, L2-216, L2-217, L2-219
// Description: A family closes its account from My Account: asked once, told it failed when it did, and left signed out when it worked.
import type { Page, Route } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

test.use({ complete: true, mocked: false });

async function account(page: Page, answer?: (route: Route, call: number) => unknown) {
  await signedIn(page, maya);
  const keys: string[] = [];
  await page.route('**/api/account', (route) => {
    if (route.request().method() !== 'DELETE') return route.fulfill({ json: maya });
    keys.push(route.request().headers()['idempotency-key']);
    return answer ? answer(route, keys.length) : route.fulfill({ status: 204 });
  });
  return keys;
}

const section = (page: Page) => page.getByRole('region', { name: 'Your data' });
const open = (page: Page) => section(page).getByRole('button', { name: 'Delete account' });
const dialog = (page: Page) => page.getByRole('alertdialog');
const confirm = (page: Page) => dialog(page).getByRole('button', { name: 'Delete account' });
const keep = (page: Page) => dialog(page).getByRole('button', { name: 'Keep my account' });

test('Your data comes last and says what closing does', async ({ page }) => {
  const keys = await account(page);
  await page.goto('/account');
  await expect(section(page)).toContainText(
    'Closing your account deletes it all. Only want to start your household again? Do that from Household.',
  );
  await expect(section(page).getByRole('link')).toHaveCount(0);
  const headings = await page.getByRole('heading', { level: 2 }).allTextContents();
  expect(headings.at(-1)).toBe('Your data');
  expect(keys).toEqual([]);
});

test('asks first, on the safe choice, and every way out sends nothing', async ({ page }) => {
  const keys = await account(page);
  await page.goto('/account');
  await open(page).click();
  await expect(dialog(page)).toHaveAccessibleName('Delete your Oggio account?');
  await expect(dialog(page)).toHaveAccessibleDescription(
    'Your household, weekly plans and every pick go with it, and you’re signed out everywhere. Your Google account isn’t touched. You can’t undo this.',
  );
  await expect(keep(page)).toBeFocused();
  await expect(dialog(page)).not.toContainText(maya.email);
  for (const [way, leave] of [
    ['Escape', () => page.keyboard.press('Escape')],
    ['Keep my account', () => keep(page).click()],
    ['Close', () => dialog(page).getByRole('button', { name: 'Close' }).click()],
    ['the backdrop', () => page.mouse.click(5, 5)],
  ] as const) {
    if (way !== 'Escape') await open(page).click();
    await expect(dialog(page), way).toBeVisible();
    await leave();
    await expect(dialog(page), way).toBeHidden();
    await expect(open(page), way).toBeFocused();
  }
  expect(keys).toEqual([]);
});

test('goes busy, then lands on Welcome with nothing of the account left', async ({ page }) => {
  let release!: () => void;
  const held = new Promise<void>((resolve) => (release = resolve));
  const keys = await account(page, async (route) => {
    await held;
    await route.fulfill({ status: 204 });
  });
  await page.goto('/account');
  await page.evaluate(() => sessionStorage.setItem('draft.about', '{}'));
  await open(page).click();
  await confirm(page).click();
  const busy = dialog(page).getByRole('button', { name: /Deleting/ });
  await expect(busy).toHaveAttribute('aria-busy', 'true', { timeout: 100 });
  await expect(keep(page)).toBeDisabled();
  await page.keyboard.press('Escape');
  await expect(dialog(page)).toBeVisible();
  await expect(dialog(page).getByRole('status')).toContainText('Deleting your account');
  release();
  await expect(page).toHaveURL(/\/$/);
  await expect(
    page.getByText(/Everything.s deleted\. Your household is gone from Oggio\./),
  ).toBeVisible();
  expect(keys).toHaveLength(1);
  expect(keys[0]).toMatch(/^[0-9a-f-]{36}$/);
  expect(await page.evaluate(() => sessionStorage.getItem('draft.about'))).toBeNull();
  expect(await page.evaluate(() => document.cookie)).not.toContain('__Host-oggio-account');
  await expect(page.getByRole('button', { name: 'Find events' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'My account' })).toHaveCount(0);
  await page.goBack();
  await expect(page.getByRole('heading', { name: 'Your data' })).toHaveCount(0);
});

test('a failure says nothing was deleted, and the retry uses the same key', async ({ page }) => {
  const keys = await account(page, (route, call) =>
    route.fulfill(call === 1 ? { status: 503, json: {} } : { status: 204 }),
  );
  await page.goto('/account');
  await open(page).click();
  await confirm(page).click();
  const alert = dialog(page).getByRole('alert');
  await expect(alert).toContainText('Couldn’t delete your account. Please try again.');
  await expect(alert).toContainText('Nothing was deleted.');
  await expect(confirm(page)).toBeFocused();
  await confirm(page).click();
  await expect(page).toHaveURL(/\/$/);
  expect(keys).toHaveLength(2);
  expect(keys[1]).toBe(keys[0]);
});

test('an ended session goes to sign in and claims nothing', async ({ page }) => {
  await account(page, (route) => route.fulfill({ status: 401, json: {} }));
  await page.goto('/account');
  await open(page).click();
  await confirm(page).click();
  await expect(page).toHaveURL(/\/sign-in\?return=%2Faccount/);
  await expect(page.getByText(/Everything’s deleted/)).toHaveCount(0);
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`the answers stack on a phone with no axe violations in ${colorScheme}`, async ({
    page,
  }) => {
    const { default: AxeBuilder } = await import('@axe-core/playwright');
    await account(page);
    await page.emulateMedia({ colorScheme });
    await page.setViewportSize({ width: 360, height: 780 });
    await page.goto('/account');
    await open(page).click();
    const panel = (await dialog(page).locator('.dialog__panel').boundingBox())!;
    const no = (await keep(page).boundingBox())!;
    const yes = (await confirm(page).boundingBox())!;
    expect(panel.width).toBeLessThanOrEqual(448);
    expect(yes.y).toBeLessThan(no.y);
    await expect(dialog(page).locator('footer button')).toHaveText([
      'Keep my account',
      'Delete account',
    ]);
    expect(Math.round(yes.width)).toBe(Math.round(no.width));
    expect(Math.min(yes.height, no.height)).toBeGreaterThanOrEqual(44);
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
  });
}

test('from a tablet Keep my account is on the left', async ({ page }) => {
  await account(page);
  await page.setViewportSize({ width: 900, height: 900 });
  await page.goto('/account');
  await open(page).click();
  expect((await keep(page).boundingBox())!.x).toBeLessThan((await confirm(page).boundingBox())!.x);
});
