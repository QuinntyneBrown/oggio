// Acceptance Test
// Traces to: L2-170, L2-175, L2-176, L2-181
// Description: On return to a shared browser, verify the session before showing a profile or photo again.
import type { BrowserContext } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { household } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { AccountPage } from '../pages/account';

const photo = 'https://lh3.googleusercontent.com/a/maya';
const first = { ...maya, pictureUrl: photo };

async function signOutElsewhere(context: BrowserContext) {
  const other = await context.newPage();
  const profile = new AccountPage(other);
  await signedIn(other, maya);
  await other.route('**/api/household', (route) => route.fulfill({ json: household() }));
  await other.route('**/api/auth/sign-out', (route) => route.fulfill({ status: 204 }));
  await other.route('**/api/home-pick', (route) => route.fulfill({ status: 204 }));
  await profile.open();
  await expect(profile.title).toHaveText(maya.name);
  await profile.signOut.click();
  await expect(other).toHaveURL('/');
  await other.close();
}

test.beforeEach(async ({ page }) => {
  await page.route('**/api/home-pick', (route) => route.fulfill({ status: 204 }));
  await page.route('**/api/auth/state', (route) =>
    route.fulfill({ json: { configured: true, pendingEmail: null } }),
  );
  await page.route('**/api/household', (route) => route.fulfill({ json: household() }));
  await page.route('https://lh3.googleusercontent.com/**', (route) =>
    route.fulfill({
      contentType: 'image/svg+xml',
      body: '<svg xmlns="http://www.w3.org/2000/svg" width="80" height="80"><rect width="80" height="80" fill="teal"/></svg>',
    }),
  );
});

test('a restored account shows only the refreshed name, email and photo', async ({
  account,
  page,
}) => {
  const next = {
    ...maya,
    name: 'Robin Chen',
    email: 'robin@example.com',
    pictureUrl: 'https://lh3.googleusercontent.com/a/robin',
  };
  let release = () => {};
  const waiting = new Promise<void>((resolve) => (release = resolve));
  let reads = 0;
  await signedIn(page, first, async (route) => {
    if (++reads === 1) return route.fulfill({ json: first });
    await waiting;
    return route.fulfill({ json: next });
  });
  await account.open();
  await expect(account.avatar.locator('img')).toBeVisible();
  await account.manage.focus();
  await account.visibility('hidden');
  await expect(account.main).not.toContainText(maya.email);
  await expect(page.locator('img[src="' + photo + '"]')).toHaveCount(0);
  await account.visibility('visible');
  await expect.poll(() => reads).toBe(2);
  await expect(account.main).not.toContainText(maya.name);
  release();
  await expect(account.title).toHaveText(next.name);
  await expect(account.email).toHaveText(next.email);
  await expect(account.manage).toBeFocused();
  for (const avatar of [account.avatar, account.accountAvatar]) {
    await expect(avatar.locator('img')).toHaveAttribute('src', next.pictureUrl);
    await expect(avatar.locator('img')).toBeVisible();
  }
  await expect(page).toHaveTitle('My account · Oggio');
  await expect(page).toHaveURL('/account');
  expect(await account.accessibilityIssues()).toEqual([]);
  expect(reads).toBe(2);
});

test('a cached account receiving 401 on return redirects once and keeps the household', async ({
  account,
  page,
  context,
  baseURL,
}) => {
  const cookie = { name: '__Host-oggio', value: 'A'.repeat(64) };
  await context.addCookies([
    {
      ...cookie,
      domain: new URL(baseURL!).hostname,
      path: '/',
      httpOnly: true,
      secure: true,
      sameSite: 'Lax',
    },
  ]);
  let reads = 0;
  let redirects = 0;
  page.on('framenavigated', (frame) => {
    if (frame === page.mainFrame() && new URL(frame.url()).pathname === '/sign-in') redirects++;
  });
  await signedIn(page, first, (route) =>
    ++reads === 1 ? route.fulfill({ json: first }) : route.fulfill({ status: 401, json: {} }),
  );
  await account.open();
  await expect(account.title).toHaveText(maya.name);
  await account.cached('pagehide');
  await account.visibility('hidden');
  await account.cached('pageshow');
  await account.visibility('visible');
  await expect(page).toHaveURL('/sign-in?return=%2Faccount');
  await expect(account.title).toHaveText('Welcome back');
  await expect(account.main).not.toContainText(maya.email);
  await expect(account.accountEntry).toHaveCount(0);
  expect(reads).toBe(2);
  expect(redirects).toBe(1);
  expect(await context.cookies(baseURL)).toContainEqual(expect.objectContaining(cookie));
});

test('another tab signed out while My Account was hidden, so no second account read is sent', async ({
  account,
  page,
  context,
}) => {
  let reads = 0;
  await signedIn(page, first, (route) => {
    reads++;
    return route.fulfill({ json: first });
  });
  await account.open();
  await expect(account.title).toHaveText(maya.name);
  await account.visibility('hidden');
  await context.clearCookies({ name: '__Host-oggio-account' });
  await account.visibility('visible');
  await expect(page).toHaveURL('/sign-in?return=%2Faccount');
  await expect(account.alert).toHaveCount(0);
  expect(reads).toBe(1);
});

test('a browser returning to Plans after another tab signed out has no account entry', async ({
  account,
  page,
  context,
  plans,
}) => {
  let reads = 0;
  await signedIn(page, first, (route) => {
    reads++;
    return route.fulfill({ json: first });
  });
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
  await plans.open();
  await expect(plans.accountEntry).toBeVisible();
  await account.visibility('hidden');
  await context.clearCookies({ name: '__Host-oggio-account' });
  await account.visibility('visible');
  await expect(plans.accountEntry).toHaveCount(0);
  await expect(page).toHaveURL('/plans');
  expect(reads).toBe(1);
});

test('signing out in a second window immediately retires the visible profile', async ({
  page,
  account,
  context,
}) => {
  let reads = 0;
  await signedIn(page, first, (route) => {
    reads++;
    return route.fulfill({ json: first });
  });
  await account.open();
  await expect(account.title).toHaveText(maya.name);
  await signOutElsewhere(context);
  await expect(page).toHaveURL('/sign-in?return=%2Faccount');
  await expect(account.main).not.toContainText(maya.email);
  await expect(account.accountEntry).toHaveCount(0);
  expect(reads).toBe(1);
});

test('Plans never opens the previous profile after another window signs out and back in', async ({
  page,
  account,
  plans,
  context,
}) => {
  const next = { ...maya, name: 'Robin Chen', email: 'robin@example.com' };
  let reads = 0;
  await signedIn(page, first, (route) => route.fulfill({ json: ++reads === 1 ? first : next }));
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
  await plans.open();
  await expect(plans.accountAvatar).toHaveText('M');
  await account.visibility('hidden');
  await signOutElsewhere(context);
  await page.evaluate(() => {
    document.cookie = '__Host-oggio-account=1; Path=/; Secure; SameSite=Lax';
  });
  await account.visibility('visible');
  await expect(plans.accountAvatar).toHaveText('R');
  await plans.accountEntry.press('Enter');
  await expect(account.title).toHaveText(next.name);
  await expect(account.email).toHaveText(next.email);
  await expect(account.main).not.toContainText(maya.email);
  expect(reads).toBe(2);
});

test('a temporary account error on Plans retries once on the next app page', async ({
  page,
  plans,
  household: family,
}) => {
  let reads = 0;
  await signedIn(page, maya, (route) =>
    ++reads === 1 ? route.fulfill({ status: 500, json: {} }) : route.fulfill({ json: maya }),
  );
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
  await plans.open();
  await expect(plans.headline).toBeVisible();
  await expect(plans.accountAvatar).toHaveCount(0);
  expect(reads).toBe(1);
  await plans.nav.tab('Household').click();
  await expect(family.headline).toBeVisible();
  await expect(family.accountEntry).toBeVisible();
  await family.accountEntry.press('Enter');
  await expect(page).toHaveURL('/account');
  expect(reads).toBe(2);
});

test('the guard, account page and shell share a failed read until an explicit retry', async ({
  page,
  account,
}) => {
  let reads = 0;
  await signedIn(page, maya, (route) =>
    ++reads === 1 ? route.fulfill({ status: 500, json: {} }) : route.fulfill({ json: maya }),
  );
  await account.open();
  await expect(account.alert).toContainText('Couldn’t load your account.');
  await expect(account.main).not.toContainText(maya.email);
  expect(reads).toBe(1);
  await account.tryAgain.press('Enter');
  await expect(account.email).toHaveText(maya.email);
  expect(reads).toBe(2);
});
