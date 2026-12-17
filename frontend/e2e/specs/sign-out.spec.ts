// Acceptance Test
// Traces to: L2-159, L2-171, L2-172, L2-175, L2-177, L2-179, L2-305
// Description: Verify the protected first read, keyboard sign-out and cleanup on a shared browser.
import type { Page } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { household } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { appearances, expectReflow, reflowSizes, setView } from '../fixtures/reflow';

const failure = 'Couldn’t sign you out. Please try again.';
const photo = 'https://lh3.googleusercontent.com/a/example';

function holdResponse() {
  let release!: () => void;
  const waiting = new Promise<void>((resolve) => (release = resolve));
  return { waiting, release };
}

test.beforeEach(async ({ page }) => {
  await page.route('**/api/household', (route) => route.fulfill({ json: household() }));
  await page.route('**/api/home-pick', (route) => route.fulfill({ status: 204 }));
  await page.route('**/api/auth/state', (route) =>
    route.fulfill({ json: { configured: true, pendingEmail: null } }),
  );
});

test('the Sign out section fits through 575 px and has a natural width from 576 px', async ({
  account,
  page,
}) => {
  await signedIn(page);
  await account.open();
  const section = account.section('Sign out');
  await expect(section.getByRole('heading', { level: 2 })).toHaveText('Sign out');
  await expect(section.locator('p')).toHaveText(
    'Your household stays saved. Sign back in with Google any time.',
  );
  await expect(account.signOut).toHaveAccessibleName('Sign out');
  await expect(account.signOut).toHaveClass(/btn--secondary/);
  await expect(account.signOut.locator('og-icon[name="sign-out"]')).toBeVisible();
  for (const width of [320, 575, 576, 1280]) {
    await page.setViewportSize({ width, height: 800 });
    const container = (await section.boundingBox())!;
    const button = (await account.signOut.boundingBox())!;
    expect(button.height).toBeGreaterThanOrEqual(44);
    if (width < 576) expect(button.width).toBeCloseTo(container.width);
    else expect(button.width).toBeLessThan(container.width);
  }
});

for (const key of ['Enter', 'Space']) {
  test(
    key + ' submits once and keeps focus on a visibly busy Sign out',
    async ({ account, page }) => {
      await signedIn(page);
      const pending = holdResponse();
      const posts: string[] = [];
      await page.route('**/api/auth/sign-out', async (route) => {
        posts.push(route.request().method() + ' ' + (route.request().postData() ?? ''));
        await pending.waiting;
        await route.fulfill({ status: 503, json: {} });
      });
      await account.open();
      await account.signOut.press(key);
      await expect(account.signOut).toHaveAccessibleName('Signing out…');
      await expect(account.signOut).toBeDisabled();
      await expect(account.signOut).toHaveAttribute('aria-busy', 'true');
      await expect(account.signOut).toBeFocused();
      await expect(account.signOut).not.toHaveCSS('color', 'rgba(0, 0, 0, 0)');
      await expect(account.signOut.locator('og-icon[name="loader"]')).toBeVisible();
      await expect(account.status).toHaveText(['Signing out']);
      await page.keyboard.press('Enter');
      await page.keyboard.press('Space');
      await page.keyboard.press('Shift+Tab');
      const preferences = page.getByRole('link', { name: 'Personalisation' });
      await expect(preferences).toBeFocused();
      await page.keyboard.press('Shift+Tab');
      await expect(account.manage).toBeFocused();
      await page.keyboard.press('Tab');
      await expect(preferences).toBeFocused();
      await page.keyboard.press('Tab');
      await expect(account.signOut).toBeFocused();
      pending.release();
      await expect(account.alert).toHaveText([failure]);
      await expect(account.signOut).toBeEnabled();
      await expect(account.signOut).toBeFocused();
      await expect(account.title).toHaveText(maya.name);
      expect(posts).toEqual(['POST ']);
    },
  );
}

/** Model old entries even though the current app keeps an account only in memory. */
async function seedAccountData(page: Page) {
  await page.evaluate(
    async (profile) => {
      sessionStorage.setItem('oggio.account.profile', JSON.stringify(profile));
      sessionStorage.setItem('draft.account.notifications', profile.email);
      sessionStorage.setItem('draft.plan', 'keep');
      sessionStorage.setItem('unrelated', 'keep');
      const mixed = await caches.open('mixed');
      for (const path of ['/api/account', '/api/account/preferences?version=2', '/api/auth/state'])
        await mixed.put(path, new Response(profile.email));
      await mixed.put('/api/household', new Response('keep'));
      await mixed.put('/api/accounting', new Response('keep'));
      const old = await caches.open('previous');
      await old.put('/api/account/sessions', new Response(profile.email));
      await old.put(profile.pictureUrl, new Response('old photo'));
      await old.put('https://example.org/api/account', new Response('keep'));
    },
    { ...maya, pictureUrl: photo },
  );
}

test('a shell tab waits for the sign-out result and works again after a refusal', async ({
  account,
  page,
}) => {
  await signedIn(page);
  const pending = holdResponse();
  await page.route('**/api/auth/sign-out', async (route) => {
    await pending.waiting;
    await route.fulfill({ status: 403, json: {} });
  });
  await account.open();
  await seedAccountData(page);
  await account.signOut.press('Enter');
  await expect(account.signOut).toBeDisabled();
  await account.nav.tab('Household').click();
  pending.release();
  await expect(account.alert).toHaveText([failure]);
  await expect(page).toHaveURL('/account');
  expect(await page.evaluate(() => sessionStorage.getItem('draft.account.notifications'))).toBe(
    maya.email,
  );
  await account.nav.tab('Household').click();
  await expect(page).toHaveURL('/household');
});

for (const status of [204, 401]) {
  test(
    'sign-out ' + status + ' clears only account entries and shows Welcome once',
    async ({ account, page, welcome }) => {
      await signedIn(page, { ...maya, pictureUrl: photo });
      await page.route(photo, (route) => route.abort());
      await page.route('**/api/auth/sign-out', (route) => route.fulfill({ status }));
      await account.open();
      await expect(account.title).toHaveText(maya.name);
      await seedAccountData(page);
      await account.signOut.click();
      await expect(page).toHaveURL('/');
      await expect(welcome.signedOut).toBeVisible();
      await expect(account.accountEntry).toHaveCount(0);
      const stored = await page.evaluate(async () => {
        const paths = [];
        for (const cache of await caches.keys())
          for (const request of await (await caches.open(cache)).keys()) {
            const url = new URL(request.url);
            paths.push(url.origin === location.origin ? url.pathname : url.href);
          }
        return { paths: paths.sort(), session: { ...sessionStorage } };
      });
      expect(stored.paths).toEqual([
        '/api/accounting',
        '/api/household',
        'https://example.org/api/account',
      ]);
      expect(stored.session).toMatchObject({ 'draft.plan': 'keep', unrelated: 'keep' });
      expect(stored.session).not.toHaveProperty(['oggio.account.profile']);
      expect(stored.session).not.toHaveProperty(['draft.account.notifications']);
      await page.reload();
      await expect(welcome.signedOut).toHaveCount(0);
    },
  );
}

test('blocked browser storage cannot reverse a completed sign-out', async ({
  account,
  page,
  welcome,
}) => {
  await signedIn(page);
  await page.route('**/api/auth/sign-out', (route) => route.fulfill({ status: 204 }));
  await account.open();
  await expect(account.title).toHaveText(maya.name);
  await page.evaluate(() => {
    for (const property of ['caches', 'sessionStorage'])
      Object.defineProperty(window, property, {
        get() {
          throw new DOMException('Storage disabled', 'SecurityError');
        },
      });
  });
  await account.signOut.press('Enter');
  await expect(page).toHaveURL('/');
  await expect(welcome.signedOut).toBeVisible();
  await expect(account.accountEntry).toHaveCount(0);
});

for (const status of [200, 401]) {
  test(
    'a delayed first read returning ' + status + ' shows progress without an account',
    async ({ account, page }) => {
      const pending = holdResponse();
      let householdReads = 0;
      page.on('request', (request) => {
        if (new URL(request.url()).pathname === '/api/household') householdReads++;
      });
      await signedIn(page, maya, async (route) => {
        await pending.waiting;
        await route.fulfill({ status, json: status === 200 ? maya : {} });
      });
      await account.open();
      await expect(account.status).toHaveText(['Loading…']);
      await expect(page.locator('og-spinner')).toBeVisible();
      await expect(account.signOut).toHaveCount(0);
      await expect(account.accountEntry).toHaveCount(0);
      await expect(account.title).toHaveCount(0);
      expect(householdReads).toBe(0);
      pending.release();
      if (status === 200) {
        await expect(account.title).toHaveText(maya.name);
        await expect(account.email).toHaveText(maya.email);
      } else {
        await expect(page).toHaveURL('/sign-in?return=%2Faccount');
        await expect(account.title).toHaveText('Welcome back');
        expect(householdReads).toBe(0);
      }
      await expect(page.locator('og-spinner')).toHaveCount(0);
    },
  );
}

test('a retry reserves the sections immediately but shows skeletons only after 200 ms', async ({
  page,
  account,
}) => {
  const pending = holdResponse();
  let reads = 0;
  await signedIn(page, maya, async (route) => {
    if (++reads === 1) return route.abort('internetdisconnected');
    await pending.waiting;
    await route.fulfill({ json: maya });
  });
  // The device list loads beside the account; hold it, so both loading states are certain.
  await page.route('**/api/account/sessions', async (route) => {
    await pending.waiting;
    const session = { name: 'Chrome on Mac', kind: 'computer', place: null, current: true };
    await route.fulfill({
      json: { sessions: [{ ...session, lastActiveAt: '2026-06-02T12:00:00Z' }] },
    });
  });
  await page.clock.install();
  await account.open();
  await expect(account.title).toHaveText('My account');
  await expect(account.alert).toHaveCount(1);
  await expect(account.alert).toContainText('Couldn’t load your account.');
  await expect(account.main).not.toContainText(maya.email);
  await page.clock.pauseAt(new Date(Date.now() + 60_000));
  await account.tryAgain.press('Enter');
  await page.clock.runFor(190);
  await expect(account.status).toHaveText(['Loading your account…', 'Loading your devices…']);
  await expect(account.signOut).toBeVisible();
  await expect(account.section('Sign-in')).toContainText('Oggio has no password of its own.');
  await expect(account.main.locator('og-skeleton')).toHaveCount(6);
  await expect(account.main.locator('og-skeleton:visible')).toHaveCount(0);
  await page.clock.runFor(35);
  await expect(account.main.locator('og-skeleton:visible')).toHaveCount(6);
  await expect(account.avatar).toHaveClass(/account-avatar--skeleton/);
  await expect(account.avatar).toBeVisible();
  await expect(account.manage).toHaveCount(0);
  const top = async () => (await account.section('Sign out').boundingBox())!.y;
  const before = await top();
  await page.clock.resume();
  pending.release();
  await expect(account.title).toHaveText(maya.name);
  await expect(account.main.locator('og-skeleton')).toHaveCount(0);
  expect(await top()).toBeCloseTo(before, 0);
  expect(reads).toBe(2);
});

test('sign-out times out at ten seconds and leaves the account available for another try', async ({
  page,
  account,
}) => {
  await signedIn(page);
  await page.clock.install();
  await page.route('**/api/auth/sign-out', () => new Promise<void>(() => {}));
  await account.open();
  await expect(account.email).toHaveText(maya.email);
  await page.clock.pauseAt(new Date(Date.now() + 60_000));
  await account.signOut.press('Enter');
  await page.clock.fastForward(9999);
  await expect(account.signOut).toBeDisabled();
  await expect(account.alert).toHaveCount(0);
  await page.clock.runFor(25);
  await expect(account.alert).toHaveText([failure]);
  await expect(account.signOut).toBeEnabled();
  await expect(account.email).toHaveText(maya.email);
  await expect(page).toHaveURL('/account');
});

for (const [size, appearance] of [
  [reflowSizes[0], appearances[0]],
  [reflowSizes[1], appearances[2]],
] as const) {
  test(
    size.name + ' in ' + appearance.name + ' keeps sign-out usable with reduced motion',
    async ({ account, page }) => {
      await setView(page, size, appearance);
      await signedIn(page);
      const pending = holdResponse();
      await page.route('**/api/auth/sign-out', async (route) => {
        await pending.waiting;
        await route.fulfill({ status: 403, json: {} });
      });
      await account.open();
      await account.signOut.press('Space');
      await expect(account.signOut).toHaveAccessibleName('Signing out…');
      await expect(account.signOut.locator('og-icon[name="loader"]')).not.toBeVisible();
      await expect(account.signOut.getByText('…', { exact: true })).toBeVisible();
      const actions = { 'Manage on Google': account.manage, 'Sign out': account.signOut };
      await expectReflow(account, 'Signing out', actions);
      expect(await account.accessibilityIssues()).toEqual([]);
      pending.release();
      await expect(account.alert).toHaveText([failure]);
      await expectReflow(account, 'Sign-out failed', actions);
      expect(await account.accessibilityIssues()).toEqual([]);
    },
  );
}
