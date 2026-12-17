// Acceptance Test
// Traces to: L2-159, L2-160, L2-165, L2-169, L2-170, L2-171, L2-172, L2-175, L2-177, L2-178, L2-179, L2-181, L2-219
// Description: My Account opens only for a signed-in browser, shows who is signed in with Google, signs out to Welcome with one message, and explains a failed read or sign-out.
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { household } from '../fixtures/household';
import { SignInPage } from '../pages/sign-in';

test.use({ complete: true });

test('a browser that is not signed in is sent to sign in before anything is asked', async ({
  account,
  page,
}) => {
  const asked: string[] = [];
  page.on('request', (request) => {
    if (request.url().includes('/api/account')) asked.push(request.url());
  });
  for (const path of ['/account', '/account/', '/account/devices']) {
    await page.goto(path);
    await expect(page).toHaveURL('/sign-in?return=%2Faccount');
    await expect(account.title).toHaveText('Welcome back');
  }
  expect(asked).toEqual([]);
});

test('signing in from the redirect lands on My Account with its heading focused', async ({
  account,
  page,
}) => {
  const screen = new SignInPage(page);
  await screen.serve({
    // Google and the return to Oggio are stood in for by the address the start answers with.
    start: async (route) => {
      await signedIn(page);
      await route.fulfill({ json: { url: '/account' } });
    },
  });
  await page.goto('/account');
  await expect(page).toHaveURL('/sign-in?return=%2Faccount');
  await screen.google.click();
  await expect(page).toHaveURL('/account');
  await expect(account.title).toHaveText(maya.name);
  await expect(account.title).toBeFocused();
  // Only the arrival moves the focus. The same page loaded again leaves it at the top.
  await page.reload();
  await expect(account.title).toHaveText(maya.name);
  await expect(account.title).not.toBeFocused();
});

test('My Account shows who is signed in with Google and where to change it', async ({
  account,
  page,
}) => {
  await signedIn(page);
  await account.open();
  await expect(page).toHaveTitle('My account · Oggio');
  await expect(page.getByRole('heading')).toHaveText([
    'Maya Rossi',
    'Sign-in',
    'Signed in on',
    'Sign out',
    'Your data',
  ]);
  await expect(account.email).toHaveText('maya.rossi@gmail.com');
  await expect(account.avatar).toHaveText('M');
  await expect(account.avatar).toHaveAttribute('aria-hidden', 'true');
  await expect(account.google).toContainText('Google');
  await expect(account.google).toContainText('maya.rossi@gmail.com · since June 2');
  await expect(account.manage).toHaveAttribute('href', 'https://myaccount.google.com');
  await expect(account.manage).toHaveAttribute('target', '_blank');
  await expect(account.manage).toHaveAttribute('rel', 'noopener noreferrer');
  await expect(account.section('Sign-in')).toContainText(
    'Oggio has no password of its own. Your name and photo come from Google — change them there.',
  );
  await expect(account.section('Sign out')).toContainText(
    'Your household stays saved. Sign back in with Google any time.',
  );
  // Nothing here changes the name, the email, the photo or a password.
  await expect(account.main.locator('input, select, textarea')).toHaveCount(0);
  // The page sits in the shell: the four tabs show and none of them is current.
  await expect(account.nav.tabs).toHaveText(['Today', 'Ahead', 'Plans', 'Household']);
  await expect(account.nav.root.locator('[aria-current]')).toHaveCount(0);
  expect(await account.accessibilityIssues()).toEqual([]);
  // A path under My Account is My Account.
  for (const path of ['/account/', '/account/anything']) {
    await page.goto(path);
    await expect(page).toHaveURL('/account');
    await expect(account.title).toHaveText('Maya Rossi');
  }
});

test('the Google row stacks below 576 px and Manage opens a private new tab by keyboard', async ({
  account,
  page,
  context,
}) => {
  await signedIn(page);
  await context.route('https://myaccount.google.com/**', (route) =>
    route.fulfill({ contentType: 'text/html', body: '<title>Google Account</title>' }),
  );
  await account.open();
  await expect(account.googleTile).toHaveAttribute('aria-hidden', 'true');
  const colours = await account.googleTile
    .locator('path[fill]')
    .evaluateAll((paths) => paths.map((path) => path.getAttribute('fill')));
  expect(colours).toEqual(['#FFC107', '#FF3D00', '#4CAF50', '#1976D2']);
  await expect(account.manage.locator('og-icon[name="arrow-up-right"]')).toBeVisible();
  await page.setViewportSize({ width: 575, height: 800 });
  const stacked = (await account.googleDetails.boundingBox())!;
  expect((await account.manage.boundingBox())!.y).toBeGreaterThanOrEqual(
    stacked.y + stacked.height,
  );
  await page.setViewportSize({ width: 576, height: 800 });
  const inline = (await account.googleDetails.boundingBox())!;
  const link = (await account.manage.boundingBox())!;
  expect(link.x).toBeGreaterThanOrEqual(inline.x + inline.width);
  expect(link.y).toBeLessThan(inline.y + inline.height);
  const opened = page.waitForEvent('popup');
  await account.manage.press('Enter');
  const tab = await opened;
  await expect(tab).toHaveURL('https://myaccount.google.com/');
  expect(await tab.evaluate(() => window.opener === null && document.referrer === '')).toBe(true);
  await tab.close();
  await expect(page).toHaveURL('/account');
  await expect(account.manage).toBeFocused();
});

test('an older account shows its year, and an account with no name shows its email name', async ({
  account,
  page,
}) => {
  await signedIn(page, { ...maya, name: '', createdAt: '2025-06-02T12:00:00Z' });
  await page.setViewportSize({ width: 390, height: 844 });
  await account.open();
  await expect(account.title).toHaveText('maya.rossi');
  await expect(account.avatar).toHaveText('m');
  await expect(account.google).toContainText('maya.rossi@gmail.com · since June 2, 2025');
  // On a phone the Sign out button is as wide as the page.
  const button = (await account.signOut.boundingBox())!;
  expect(Math.round(button.width)).toBe(390 - 2 * 20);
  expect(await account.accessibilityIssues()).toEqual([]);
});

test('the Google photo covers the initial, and the initial stays when it cannot load', async ({
  account,
  page,
}) => {
  const pixel = Buffer.from(
    'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==',
    'base64',
  );
  let photo = { contentType: 'image/png', body: pixel };
  const referrers: (string | null)[] = [];
  await page.route('https://lh3.googleusercontent.com/**', async (route) => {
    referrers.push(await route.request().headerValue('referer'));
    await route.fulfill(photo);
  });
  await signedIn(page, { ...maya, pictureUrl: 'https://lh3.googleusercontent.com/a/maya=s96-c' });
  await account.open();
  const image = account.avatar.locator('img');
  await expect(image).toHaveJSProperty('complete', true);
  await expect(image).toHaveAttribute('alt', '');
  await expect(image).toHaveAttribute('referrerpolicy', 'no-referrer');
  expect(referrers).toEqual([null]);
  await expect(image).toHaveAttribute('decoding', 'async');
  await expect(image).toHaveCSS('object-fit', 'cover');
  await expect(image).toHaveAttribute('width', '72');
  await expect(image).toHaveAttribute('height', '72');
  expect(await image.evaluate((img: HTMLImageElement) => [img.width, img.height])).toEqual([
    72, 72,
  ]);
  // The letter is underneath, so nothing shifts while the photo loads.
  await expect(account.avatar).toHaveText('M');
  photo = { contentType: 'image/png', body: Buffer.from('not a picture') };
  await page.reload();
  await expect(account.avatar).toHaveText('M');
  await expect(image).toHaveCount(0);
});

test('Sign out waits, then lands on Welcome with one message', async ({
  account,
  welcome,
  page,
}) => {
  await signedIn(page);
  const posts: string[] = [];
  let finish!: () => void;
  await page.route('**/api/auth/sign-out', async (route) => {
    posts.push(route.request().method() + ' ' + (route.request().postData() ?? ''));
    await new Promise<void>((resolve) => (finish = resolve));
    await route.fulfill({ status: 204 });
  });
  await account.open();
  await expect(account.signOut).toHaveAccessibleName('Sign out');
  await account.signOut.click();
  await expect(account.signOut).toHaveAccessibleName('Signing out…');
  await expect(account.signOut).toBeDisabled();
  await expect(account.signOut).toHaveAttribute('aria-busy', 'true');
  await expect(account.status).toHaveText(['Signing out']);
  // The rest of the page stays usable while it waits.
  await expect(account.manage).toBeVisible();
  finish();
  await expect(page).toHaveURL('/');
  await expect(welcome.signedOut).toBeVisible();
  await expect(welcome.findEvents).toBeVisible();
  // A POST with no body, sent once.
  expect(posts).toEqual(['POST ']);
  // L2-172: nothing of the account stays in this browser once it is signed out.
  const kept = await page.evaluate(async () => ({
    stored: JSON.stringify({ ...sessionStorage }) + JSON.stringify({ ...localStorage }),
    caches: await caches.keys(),
    cookie: document.cookie,
  }));
  for (const value of [maya.email, maya.name])
    expect(kept.stored + kept.cookie).not.toContain(value);
  expect(kept.caches).toEqual([]);
  expect(kept.cookie).not.toContain('__Host-oggio-account');
  expect(await welcome.accessibilityIssues()).toEqual([]);
  await welcome.button('Dismiss').click();
  await expect(welcome.signedOut).toHaveCount(0);
  // Back meets the guard, never a kept copy of My Account.
  await page.goBack();
  await expect(page).toHaveURL('/sign-in?return=%2Faccount');
  // The message shows once. The household still opens on this browser.
  await page.goto('/');
  await expect(page).toHaveURL('/today');
  await expect(welcome.signedOut).toHaveCount(0);
});

test('after sign-out Find events uses the separate household on this browser', async ({
  account,
  welcome,
  page,
}) => {
  await signedIn(page);
  let local = false;
  await page.route('**/api/household', (route) =>
    route.fulfill({ json: local ? { ...household(true), next: 'faith' } : household() }),
  );
  await page.route('**/api/auth/sign-out', (route) => {
    local = true;
    return route.fulfill({ status: 204 });
  });
  await account.open();
  await account.signOut.click();
  await expect(welcome.signedOut).toBeVisible();
  await welcome.findEvents.click();
  await expect(page).toHaveURL('/setup/faith');
});

test('reloading Welcome consumes the sign-out confirmation even before dismissal', async ({
  account,
  welcome,
  page,
}) => {
  await signedIn(page);
  await page.route('**/api/auth/sign-out', (route) => route.fulfill({ status: 204 }));
  await account.open();
  await account.signOut.press('Enter');
  await expect(welcome.signedOut).toHaveText(
    'You’re signed out. Your household is saved for next time.',
  );
  await page.route('**/api/household', (route) => route.fulfill({ status: 401 }));
  await page.reload();
  await expect(welcome.headline).toBeVisible();
  await expect(welcome.signedOut).toHaveCount(0);
});

test('on a phone the signed-out message sits above the footer and goes after six seconds', async ({
  account,
  welcome,
  page,
}) => {
  await signedIn(page);
  await page.route('**/api/auth/sign-out', (route) => route.fulfill({ status: 204 }));
  await page.setViewportSize({ width: 390, height: 844 });
  await account.open();
  await expect(account.signOut).toBeEnabled();
  await page.clock.install({ time: new Date('2026-07-11T12:00:00Z') });
  // Exclude wall time spent on the request, layout checks and browser automation.
  await page.clock.pauseAt(new Date('2026-07-11T12:01:00Z'));
  await account.signOut.click();
  await expect
    .poll(async () => {
      await page.clock.runFor(16);
      return welcome.signedOut.isVisible();
    })
    .toBe(true);
  await expect
    .poll(async () => {
      const toast = (await welcome.signedOut.boundingBox())!;
      return toast.y + toast.height;
    })
    .toBeLessThanOrEqual((await welcome.footer.boundingBox())!.y);
  await page.clock.fastForward(5_900);
  await expect(welcome.signedOut).toBeVisible();
  await page.clock.runFor(200);
  await expect(welcome.signedOut).toHaveCount(0);
});

test('the sections stack on small screens and sit side by side from 992 px', async ({
  account,
  page,
}) => {
  await signedIn(page);
  const boxes = async () => ({
    signIn: (await account.section('Sign-in').boundingBox())!,
    devices: (await account.section('Signed in on').boundingBox())!,
    signOut: (await account.section('Sign out').boundingBox())!,
    avatar: (await account.main.locator('.account-avatar').boundingBox())!,
    name: await account.title.evaluate((heading) => getComputedStyle(heading).fontSize),
  });
  // XS: one column with 20 px at each side, the sections 32 px apart, and a 72 px avatar.
  await page.setViewportSize({ width: 360, height: 780 });
  await account.open();
  let at = await boxes();
  expect([at.signIn.x, at.signIn.width]).toEqual([20, 320]);
  expect([at.signOut.x, at.signOut.width]).toEqual([20, 320]);
  expect(Math.round(at.devices.y - (at.signIn.y + at.signIn.height))).toBe(32);
  expect(Math.round(at.signOut.y - (at.devices.y + at.devices.height))).toBe(32);
  expect([at.avatar.width, at.avatar.height, at.name]).toEqual([72, 72, '32px']);
  // The last section clears the bottom bar by at least 48 px when the page is scrolled to its end.
  await account.scrollToEnd();
  const end = await account.contentEnd();
  expect((await account.tabBar()).top - end).toBeGreaterThanOrEqual(48);
  // MD: still one column, with a larger name.
  await page.setViewportSize({ width: 800, height: 900 });
  at = await boxes();
  expect(at.signOut.y).toBeGreaterThan(at.signIn.y + at.signIn.height);
  expect([at.avatar.width, at.name]).toEqual([72, '40px']);
  // LG and XL: Sign out sits beside the first section, which takes two thirds of the width.
  for (const [width, name] of [
    [1000, '40px'],
    [1280, '52px'],
  ] as const) {
    await page.setViewportSize({ width, height: 900 });
    at = await boxes();
    expect([width, Math.round(at.signOut.y), at.name]).toEqual([
      width,
      Math.round(at.signIn.y),
      name,
    ]);
    expect(at.signOut.x).toBeGreaterThan(at.signIn.x + at.signIn.width);
    expect(at.signIn.width / at.signOut.width).toBeGreaterThan(1.9);
    expect(at.avatar.width).toBe(72);
  }
});

test('every control is a 44 px target, reached in page order', async ({ account, page }) => {
  await signedIn(page);
  await page.setViewportSize({ width: 390, height: 844 });
  await account.open();
  const controls = {
    'My account': account.accountEntry,
    'Manage on Google (opens in a new tab)': account.manage,
    'Personalisation What you’re into': page.getByRole('link', { name: 'Personalisation' }),
    'Sign out': account.signOut,
  };
  for (const [name, control] of Object.entries(controls)) {
    const target = (await control.boundingBox())!;
    expect(Math.min(target.width, target.height), name).toBeGreaterThanOrEqual(44);
  }
  // The shell first, then the page in reading order, then the bottom bar.
  for (const name of [
    'Skip to content',
    'Oggio, Today',
    ...Object.keys(controls),
    'Delete account',
    'Today',
  ]) {
    await page.keyboard.press('Tab');
    await expect(page.locator(':focus')).toHaveAccessibleName(name);
  }
  // The avatar beside the name is decoration: only the shell's link is named.
  await expect(account.main.locator('.account-avatar')).toHaveAttribute('aria-hidden', 'true');
  await expect(page.getByRole('link', { name: 'My account' })).toHaveCount(1);
  // One main region, one h1, and each section named by its h2.
  await expect(page.getByRole('main')).toHaveCount(1);
  await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
  await expect(page.getByRole('heading', { level: 2 })).toHaveText([
    'Sign-in',
    'Signed in on',
    'Sign out',
    'Your data',
  ]);
});

test('Household says where the household is kept, with an account and without', async ({
  household: screen,
  page,
}) => {
  const data = page.getByRole('region', { name: 'Your data' });
  await screen.open();
  await expect(data).toContainText(
    "There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them.",
  );
  await signedIn(page);
  await page.reload();
  await expect(data).toContainText(
    'Your household is saved to your Oggio account, so it opens wherever you sign in.',
  );
  await expect(data).not.toContainText("There's no account");
  // Delete everything is the same button for both.
  await expect(screen.privacy.deleteEverything).toBeVisible();
});

test.describe('when a call fails', () => {
  test.use({ mocked: false });

  test.beforeEach(async ({ page }) => {
    await page.route('**/api/household', (route) => route.fulfill({ json: household(true) }));
  });

  test('a photo arriving after three seconds leaves both initials in place', async ({
    account,
    page,
  }) => {
    const pictureUrl = 'https://lh3.googleusercontent.com/a/robin';
    await signedIn(page, { ...maya, name: 'robin', pictureUrl });
    let release = () => {};
    const held = new Promise<void>((resolve) => (release = resolve));
    await page.route(pictureUrl, async (route) => {
      await held;
      await route.fulfill({
        contentType: 'image/svg+xml',
        body: '<svg xmlns="http://www.w3.org/2000/svg" width="12" height="12"/>',
      });
    });
    await page.clock.install();
    await page.goto('/account', { waitUntil: 'domcontentloaded' });
    const circles = [account.avatar, account.accountAvatar];
    for (const circle of circles) {
      await expect(circle.locator('img')).toHaveCount(1);
      await expect(circle).toHaveText('r');
      await expect(circle).toHaveCSS('text-transform', 'uppercase');
    }
    await page.clock.fastForward(3001);
    for (const circle of circles) await expect(circle.locator('img')).toHaveCount(0);
    release();
    expect(await account.accessibilityIssues()).toEqual([]);
    for (const circle of circles) {
      await expect(circle).toHaveText('r');
      await expect(circle.locator('img')).toHaveCount(0);
    }
  });

  test('a failed sign-out says so once and leaves the visitor signed in', async ({
    account,
    page,
  }) => {
    await signedIn(page);
    let status = 503;
    await page.route('**/api/auth/sign-out', (route) => route.fulfill({ status, json: {} }));
    await account.open();
    await account.signOut.click();
    await expect(account.alert).toHaveText('Couldn’t sign you out. Please try again.');
    await expect(page).toHaveURL('/account');
    await expect(account.signOut).toBeEnabled();
    await expect(account.signOut).toHaveAccessibleName('Sign out');
    await expect(account.title).toHaveText('Maya Rossi');
    // A session that had already ended is signed out all the same.
    status = 401;
    await page.route('**/api/home-pick', (route) => route.fulfill({ status: 204 }));
    await account.signOut.click();
    await expect(page).toHaveURL('/');
  });

  test('a failed read offers another try and Sign out, and shows no stale account', async ({
    account,
    page,
  }) => {
    let fails = true;
    let release = () => {};
    await signedIn(page, maya, async (route) => {
      if (fails) return route.fulfill({ status: 500, json: {} });
      await new Promise<void>((resolve) => (release = resolve));
      return route.fulfill({ json: maya });
    });
    await account.open();
    await expect(account.title).toHaveText('My account');
    await expect(account.alert).toContainText('Couldn’t load your account.');
    await expect(account.alert).toContainText(
      'Nothing has changed. Try again, or sign out if that’s what you came to do.',
    );
    await expect(account.main).not.toContainText('maya.rossi@gmail.com');
    await expect(account.signOut).toBeVisible();
    expect(await account.accessibilityIssues()).toEqual([]);
    // Trying again shows the skeleton while the read is slow, then the account.
    fails = false;
    await account.tryAgain.click();
    await expect(account.status).toHaveText(['Loading your account…']);
    await expect(account.main.locator('og-skeleton').first()).toBeVisible();
    await expect(account.alert).toHaveCount(0);
    // The sections keep their place when the account takes the skeleton's.
    const places = () =>
      Promise.all(
        (['Sign-in', 'Signed in on', 'Sign out'] as const).map(async (name) =>
          Math.round((await account.section(name).getByRole('heading').boundingBox())!.y),
        ),
      );
    const waiting = await places();
    release();
    await expect(account.title).toHaveText('Maya Rossi');
    await expect(account.main.locator('og-skeleton')).toHaveCount(0);
    expect(await places()).toEqual(waiting);
  });

  test('offline, the page says it could not load and shows no account', async ({
    account,
    page,
  }) => {
    let online = false;
    await signedIn(page, maya, (route) =>
      online ? route.fulfill({ json: maya }) : route.abort('internetdisconnected'),
    );
    await account.open();
    await expect(account.title).toHaveText('My account');
    await expect(account.alert).toContainText('Couldn’t load your account.');
    await expect(account.main).not.toContainText(maya.email);
    await expect(account.tryAgain).toBeVisible();
    await expect(account.signOut).toBeVisible();
    // Back online, a quick read shows the account with no skeleton in between.
    online = true;
    await page.evaluate(() => {
      const seen = { skeleton: false };
      Object.assign(window, { seen });
      const watch = () => {
        for (const line of document.querySelectorAll('og-skeleton'))
          if (line.checkVisibility({ visibilityProperty: true })) seen.skeleton = true;
        requestAnimationFrame(watch);
      };
      watch();
    });
    await account.tryAgain.click();
    await expect(account.title).toHaveText(maya.name);
    expect(
      await page.evaluate(() => (window as unknown as { seen: { skeleton: boolean } }).seen),
    ).toEqual({
      skeleton: false,
    });
  });

  test('a family is never stuck on the failed page: Sign out still works', async ({
    account,
    page,
  }) => {
    await signedIn(page, maya, (route) => route.fulfill({ status: 500, json: {} }));
    await page.route('**/api/auth/sign-out', (route) => route.fulfill({ status: 204 }));
    await page.route('**/api/home-pick', (route) => route.fulfill({ status: 204 }));
    await account.open();
    await expect(account.alert).toContainText('Couldn’t load your account.');
    await account.signOut.click();
    await expect(page).toHaveURL('/');
  });

  test('a session that has ended goes to sign in once', async ({ account, page }) => {
    await page.route('**/api/auth/state', (route) =>
      route.fulfill({ json: { configured: true, pendingEmail: null } }),
    );
    await page.route('**/api/home-pick', (route) => route.fulfill({ status: 204 }));
    const reads: number[] = [];
    await signedIn(page, maya, (route) => {
      reads.push(401);
      return route.fulfill({ status: 401, json: {} });
    });
    await account.open();
    await expect(page).toHaveURL('/sign-in?return=%2Faccount');
    await expect(account.title).toHaveText('Welcome back');
    expect(reads).toEqual([401]);
  });
});
