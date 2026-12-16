// Acceptance Test
// Traces to: L2-173, L2-174, L2-180, L2-181
// Description: A signed-in family reaches My Account from an avatar in the shell on every app page. A household with no account sees no avatar and asks nothing.
import type { Page } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { household, resumeSetup } from '../fixtures/household';

test.use({ complete: true });

const tabs = ['Today', 'Ahead', 'Plans', 'Household'] as const;

/** Every read of who is signed in that the page makes. */
function accountReads(page: Page) {
  const reads: string[] = [];
  page.on('request', (request) => {
    if (new URL(request.url()).pathname === '/api/account') reads.push(request.method());
  });
  return reads;
}

test('a household with no account sees four tabs, no avatar, and asks nothing', async ({
  today,
  page,
}) => {
  const reads = accountReads(page);
  for (const tab of tabs) {
    await page.goto('/' + tab.toLowerCase());
    await expect(today.nav.tabs).toHaveText([...tabs]);
    await expect(today.accountEntry).toHaveCount(0);
    await expect(today.accountAvatar).toHaveCount(0);
  }
  expect(reads).toEqual([]);
});

for (const width of [390, 1280]) {
  test(`at ${width} px the avatar leads to My Account from every app page`, async ({
    today,
    account,
    page,
  }) => {
    const reads = accountReads(page);
    await signedIn(page);
    await page.setViewportSize({ width, height: 844 });
    await today.open();
    for (const tab of tabs) {
      await today.nav.tab(tab).click();
      await expect(page).toHaveURL('/' + tab.toLowerCase());
      await expect(today.accountEntry).toHaveCount(1);
      await expect(today.accountEntry).toHaveAttribute('href', '/account');
      await expect(today.accountEntry).not.toHaveAttribute('aria-current');
      // The entry is not a tab: the same four stay, in the same order.
      await expect(today.nav.tabs).toHaveText([...tabs]);
      const target = (await today.accountEntry.boundingBox())!;
      expect(target.width).toBeGreaterThanOrEqual(44);
      expect(target.height).toBeGreaterThanOrEqual(44);
    }
    expect(await today.accessibilityIssues()).toEqual([]);
    await today.accountEntry.click();
    await expect(page).toHaveURL('/account');
    await expect(account.title).toBeFocused();
    await expect(account.accountEntry).toHaveAttribute('aria-current', 'page');
    await expect(account.nav.root.locator('[aria-current]')).toHaveCount(0);
    expect(await account.accessibilityIssues()).toEqual([]);
    // One read per page load, however many pages the family opens.
    expect(reads).toEqual(['GET']);
  });
}

test('the avatar is 34 px in the top bar and 36 px in the sidebar, with the Google photo', async ({
  household: screen,
  today,
  page,
}) => {
  const pixel = Buffer.from(
    'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==',
    'base64',
  );
  await page.route('https://lh3.googleusercontent.com/**', (route) =>
    route.fulfill({ contentType: 'image/png', body: pixel }),
  );
  await signedIn(page, { ...maya, pictureUrl: 'https://lh3.googleusercontent.com/a/maya=s96-c' });
  const size = async () => {
    const box = (await today.accountAvatar.boundingBox())!;
    return [box.width, box.height];
  };
  await page.setViewportSize({ width: 390, height: 844 });
  await today.open();
  expect(await size()).toEqual([34, 34]);
  const photo = today.accountAvatar.locator('img');
  await expect(photo).toHaveJSProperty('complete', true);
  await expect(photo).toHaveAttribute('alt', '');
  await expect(photo).toHaveAttribute('referrerpolicy', 'no-referrer');
  await expect(photo).toHaveAttribute('decoding', 'async');
  await expect(photo).toHaveAttribute('loading', 'eager');
  await expect(photo).toHaveAttribute('width', '34');
  await expect(photo).toHaveAttribute('height', '34');
  // The letter is underneath, and the entry is named for where it leads, never by the picture.
  await expect(today.accountAvatar).toHaveText('M');
  await expect(today.accountAvatar).toHaveAttribute('aria-hidden', 'true');
  await page.setViewportSize({ width: 1280, height: 900 });
  expect(await size()).toEqual([34, 34]);
  await screen.open();
  expect(await size()).toEqual([36, 36]);
});

test('the avatar follows the wordmark on a phone and the tabs on a wide screen', async ({
  today,
  page,
}) => {
  await signedIn(page);
  const tabThrough = async (...names: string[]) => {
    for (const name of names) {
      await page.keyboard.press('Tab');
      await expect(page.locator(':focus')).toHaveAccessibleName(name);
    }
  };
  await page.setViewportSize({ width: 390, height: 844 });
  await today.open();
  await expect(today.accountEntry).toHaveCount(1);
  await tabThrough('Skip to content', 'Oggio, Today', 'My account');
  await page.setViewportSize({ width: 1280, height: 900 });
  await today.open();
  await expect(today.accountEntry).toHaveCount(1);
  await tabThrough('Skip to content', 'Oggio, Today', ...tabs, 'My account');
});

test('during setup the tabs and the avatar are hidden, and My Account still opens', async ({
  account,
  page,
}) => {
  await signedIn(page);
  await resumeSetup(page, 'faith');
  await expect(page).toHaveURL('/setup/faith');
  await expect(account.accountEntry).toHaveCount(0);
  await account.open();
  await expect(account.title).toHaveText('Maya Rossi');
  await expect(account.nav.root).toHaveCount(0);
  await expect(account.accountEntry).toHaveCount(0);
  await expect(account.signOut).toBeVisible();
});

test('signing up from the no-account choice shows the avatar with no reload', async ({
  today,
  page,
}) => {
  const reads = accountReads(page);
  await page.route('**/api/auth/state', (route) =>
    route.fulfill({
      json: {
        configured: true,
        pendingEmail: maya.email,
        pendingExpiresInMs: 60_000,
        pendingVersion: 'B'.repeat(64),
      },
    }),
  );
  await page.route('**/api/account', (route) => route.fulfill({ json: maya }));
  await page.route('**/api/auth/pending/accept', async (route) => {
    // The server signs the browser in with its answer, and sets the hint beside the session.
    await page.evaluate(() => {
      document.cookie = '__Host-oggio-account=1; Path=/; Secure; SameSite=Lax';
    });
    return route.fulfill({ json: { next: '/today' } });
  });
  await page.goto('/sign-in?state=no-account');
  expect(reads).toEqual([]);
  await page.getByRole('button', { name: 'Sign up with ' + maya.email }).click();
  await expect(page).toHaveURL('/today');
  await expect(today.accountEntry).toHaveCount(1);
  expect(reads).toEqual(['GET']);
});

test('after signing out the avatar is gone and the tabs stay', async ({
  account,
  welcome,
  today,
  page,
}) => {
  await signedIn(page);
  await page.route('**/api/auth/sign-out', (route) => route.fulfill({ status: 204 }));
  await account.open();
  await expect(account.accountEntry).toHaveCount(1);
  await account.signOut.click();
  await expect(page).toHaveURL('/');
  await welcome.start();
  await expect(page).toHaveURL('/today');
  await expect(today.nav.tabs).toHaveText([...tabs]);
  await expect(today.accountEntry).toHaveCount(0);
});

test.describe('when the account read is slow or refused', () => {
  test.use({ mocked: false });

  test.beforeEach(async ({ page }) => {
    await page.route('**/api/household', (route) => route.fulfill({ json: household(true) }));
  });

  test('a session that has ended shows no avatar and no error', async ({
    household: screen,
    page,
  }) => {
    await signedIn(page, maya, (route) => route.fulfill({ status: 401, json: {} }));
    await screen.open();
    await expect(screen.title).toHaveText('Your household');
    await expect(screen.accountEntry).toHaveCount(0);
    await expect(screen.accountAvatar).toHaveCount(0);
    await expect(screen.alert).toHaveCount(0);
  });

  test('a failed read shows no avatar and keeps its place, so nothing moves when one succeeds', async ({
    household: screen,
    page,
  }) => {
    let fails = true;
    await signedIn(page, maya, (route) =>
      fails ? route.fulfill({ status: 500, json: {} }) : route.fulfill({ json: maya }),
    );
    await page.setViewportSize({ width: 390, height: 844 });
    await screen.open();
    await expect(screen.title).toHaveText('Your household');
    // Nothing shows where the avatar would be, and the page says nothing about it.
    await expect(screen.accountEntry).toHaveCount(0);
    await expect(screen.accountAvatar).toHaveCount(0);
    await expect(screen.alert).toHaveCount(0);
    const place = async () => Math.round((await screen.title.boundingBox())!.y);
    const without = await place();
    // The next load reads again. The avatar arrives, and the page under the bar has not moved.
    fails = false;
    await page.reload();
    await expect(screen.accountEntry).toHaveCount(1);
    expect(await place()).toBe(without);
  });

  test('a circle keeps the place of the avatar while the account is read', async ({
    household: screen,
    page,
  }) => {
    let finish = () => {};
    await signedIn(page, maya, async (route) => {
      await new Promise<void>((resolve) => (finish = resolve));
      return route.fulfill({ json: maya });
    });
    await page.setViewportSize({ width: 390, height: 844 });
    await screen.open();
    await expect(screen.title).toHaveText('Your household');
    await expect(screen.accountAvatar).toHaveClass(/account-avatar--skeleton/);
    await expect(screen.accountAvatar).toHaveText('');
    await expect(screen.accountEntry).toHaveCount(0);
    const before = await screen.accountAvatar.boundingBox();
    finish();
    await expect(screen.accountEntry).toHaveCount(1);
    await expect(screen.accountAvatar).toHaveText('M');
    expect(await screen.accountAvatar.boundingBox()).toEqual(before);
  });
});
