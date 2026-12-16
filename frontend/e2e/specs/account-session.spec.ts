// Acceptance Test
// Traces to: L2-157, L2-170, L2-171, L2-175, L2-176, L2-180, L2-181
// Description: On return to a shared browser, verify the session before showing a profile or photo again.
import type { BrowserContext, Route } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { household } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { AccountPage } from '../pages/account';
import { SignInPage } from '../pages/sign-in';

const photo = 'https://lh3.googleusercontent.com/a/maya';
const first = { ...maya, pictureUrl: photo };
const robin = { ...maya, name: 'Robin Chen', email: 'robin@example.com' };

function holdResponse() {
  let resolve!: () => void;
  const promise = new Promise<void>((finish) => (resolve = finish));
  return { promise, resolve };
}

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

for (const method of ['Google return', 'pending acceptance']) {
  test(
    'a second sign-in by ' + method + ' refreshes an already open profile',
    async ({ page, context, account }) => {
      const other = await context.newPage();
      const a = new SignInPage(page);
      const b = new SignInPage(other);
      const pending = method === 'pending acceptance';
      let member = maya;
      let reads = 0;
      const change = async (route: Route) => {
        member = robin;
        await route.fulfill({ json: pending ? { next: '/plans' } : { url: '/plans' } });
      };
      await page.route('**/api/account', (route) => {
        reads++;
        return route.fulfill({ json: member });
      });
      await other.route('**/api/account', (route) => route.fulfill({ json: member }));
      await other.route('**/api/household', (route) => route.fulfill({ json: household(true) }));
      await other.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
      await other.route('**/api/auth/pending/accept', change);
      await a.serve({
        start: async (route) => {
          await page.evaluate(() => {
            document.cookie = '__Host-oggio-account=1; Path=/; Secure; SameSite=Lax';
          });
          await route.fulfill({ json: { url: '/account' } });
        },
      });
      await b.serve({ pendingEmail: pending ? robin.email : null, start: change });
      await a.open();
      await b.open('sign-in', pending ? '?state=no-account' : '');
      const finish = pending ? b.accept : b.google;
      await expect(finish).toBeVisible();
      await a.google.press('Enter');
      await expect(account.title).toHaveText(maya.name);
      await expect(finish).toBeVisible();
      await finish.press('Enter');
      await expect(other).toHaveURL('/plans');
      await expect(account.email).toHaveText(robin.email);
      await expect(account.main).not.toContainText(maya.email);
      expect(b.discards).toBe(0);
      expect(reads).toBe(2);
      await other.close();
    },
  );
}

test('a late household on restored My Account never replaces the newer household', async ({
  page,
  account,
}) => {
  await signedIn(page);
  const blocked = holdResponse();
  let reads = 0;
  await page.route('**/api/household', async (route) => {
    const read = ++reads;
    if (read === 2) await blocked.promise;
    await route.fulfill({ json: household(read === 3) });
  });
  await page.setViewportSize({ width: 1280, height: 850 });
  await account.open();
  await expect(account.nav.footer).toContainText('Maya’s household');
  await account.visibility('hidden');
  await account.visibility('visible');
  await expect.poll(() => reads).toBe(2);
  await account.visibility('hidden');
  await account.visibility('visible');
  await expect(account.nav.footer).toContainText('Anastasia-Marguerite’s household');
  const late = page.waitForResponse('**/api/household');
  blocked.resolve();
  await (await late).finished();
  await account.nav.tab('Household').click();
  await expect(page).toHaveURL('/household');
  await expect(account.nav.footer).toContainText('Anastasia-Marguerite’s household');
  await expect(account.main).not.toContainText('Maya');
});

test('sign-out elsewhere retires a household still loading on the first visit to Plans', async ({
  page,
  context,
  plans,
}) => {
  await signedIn(page);
  const blocked = holdResponse();
  let reads = 0;
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
  await page.route('**/api/household', async (route) => {
    const read = ++reads;
    if (read === 1) await blocked.promise;
    await route.fulfill({ json: household(read > 1) });
  });
  await page.setViewportSize({ width: 1280, height: 850 });
  await page.goto('/plans', { waitUntil: 'domcontentloaded' });
  await expect.poll(() => reads).toBe(1);
  await signOutElsewhere(context);
  blocked.resolve();
  await expect(plans.nav.footer).toContainText('Anastasia-Marguerite’s household');
  await expect(plans.accountEntry).toHaveCount(0);
  expect(reads).toBe(2);
});

test('a failed sign-out after switching tabs restores only the current profile', async ({
  page,
  account,
}) => {
  let reads = 0;
  await signedIn(page, maya, (route) => route.fulfill({ json: ++reads === 1 ? maya : robin }));
  const blocked = holdResponse();
  await page.route('**/api/auth/sign-out', async (route) => {
    await blocked.promise;
    await route.fulfill({ status: 503, json: {} });
  });
  await account.open();
  await expect(account.title).toHaveText(maya.name);
  await account.signOut.click();
  await expect(account.signOut).toBeDisabled();
  await account.visibility('hidden');
  await account.visibility('visible');
  blocked.resolve();
  await expect(account.alert).toHaveText('Couldn’t sign you out. Please try again.');
  await expect(account.title).toHaveText(robin.name);
  await expect(account.signOut).toBeEnabled();
  expect(reads).toBe(2);
});

test('a 401 during a failed sign-out leaves My Account for sign-in once', async ({
  page,
  account,
}) => {
  let reads = 0;
  const reading = holdResponse();
  const leaving = holdResponse();
  await signedIn(page, maya, async (route) => {
    if (++reads === 1) return route.fulfill({ json: maya });
    await reading.promise;
    await route.fulfill({ status: 401, json: {} });
  });
  await page.route('**/api/auth/sign-out', async (route) => {
    await leaving.promise;
    await route.fulfill({ status: 503, json: {} });
  });
  await account.open();
  await expect(account.title).toHaveText(maya.name);
  await account.visibility('hidden');
  await account.visibility('visible');
  await expect.poll(() => reads).toBe(2);
  await account.signOut.click();
  await expect(account.signOut).toBeDisabled();
  reading.resolve();
  await expect
    .poll(() => page.evaluate(() => document.cookie))
    .not.toContain('__Host-oggio-account');
  leaving.resolve();
  await expect(page).toHaveURL('/sign-in?return=%2Faccount');
  await expect(account.title).toHaveText('Welcome back');
  expect(reads).toBe(2);
});

test('an anonymous browser denying session storage can still use the app and start Google', async ({
  page,
  plans,
}) => {
  const signIn = new SignInPage(page);
  await signIn.serve();
  await page.addInitScript(() => {
    Object.defineProperty(window, 'sessionStorage', {
      get() {
        throw new DOMException('Storage disabled', 'SecurityError');
      },
    });
  });
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
  await plans.open();
  await expect(plans.headline).toBeVisible();
  await expect(plans.accountEntry).toHaveCount(0);
  await page.goto('/account');
  await expect(page).toHaveURL('/sign-in?return=%2Faccount');
  await signIn.google.press('Enter');
  await expect(page).toHaveURL('/sign-in?state=cancelled');
});
