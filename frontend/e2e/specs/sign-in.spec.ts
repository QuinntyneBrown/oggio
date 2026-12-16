// Acceptance Test
// Traces to: L2-152, L2-153, L2-154, L2-155, L2-156, L2-157, L2-158, L2-161, L2-163, L2-164, L2-165, L2-166, L2-167
// Description: The sign-up and sign-in pages: their words, the wait for Google, each way an attempt can end, the no-account choice and the return address.
import { household } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { LegalDocument } from '../pages/legal-document';
import { pendingVersion, SignInPage } from '../pages/sign-in';

const cancelled = 'The Google window closed before you finished. Try again when you’re ready.';
const failing = 'Couldn’t sign you in right now. Please try again in a moment.';
const limited = 'Too many tries. Wait a minute, then try again.';

test('sign-up says what it takes from Google and links to sign-in', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve();
  await screen.open('sign-up', '?return=%2Fplans');
  await expect(page).toHaveTitle('Sign up · Oggio');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(
    'Get a pick for your family, every day',
  );
  await expect(screen.lead).toHaveText(
    'Sign up with Google, then tell us who’s in your family. It takes about two minutes.',
  );
  await expect(screen.google).toHaveAccessibleName('Sign up with Google');
  await expect(screen.google.locator('svg[aria-hidden=true] path[fill]')).toHaveCount(4);
  await expect(screen.privacyLine.locator('og-icon[name="lock"]')).toBeVisible();
  await expect(screen.privacyLine).toHaveText(
    'We get your name, email, Google ID and photo link from Google. We never post or read your contacts.',
  );
  await expect(screen.switchPrompt).toHaveText('Already have an account? Sign in');
  await expect(screen.agreement).toHaveText(
    'By signing up you agree to Oggio’s terms and privacy policy.',
  );
  await expect(page.getByRole('heading')).toHaveCount(1);
  await expect(page.locator('.auth__actions').getByRole('button')).toHaveCount(1);
  expect(await screen.accessibilityIssues()).toEqual([]);
  // The other mode keeps the return address.
  await screen.link('Sign in').click();
  await expect(page).toHaveURL(/\/sign-in\?return=%2Fplans$/);
  await expect(page).toHaveTitle('Sign in · Oggio');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Welcome back');
  await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
  await expect(screen.agreement).toHaveCount(0);
});

test('both sign-up policies open on this site in separate tabs', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve();
  await screen.open('sign-up', '?return=%2Fplans');
  for (const [link, path, heading] of [
    [screen.terms, '/terms', 'Oggio terms of use'],
    [screen.privacy, '/privacy', 'Household data in Oggio'],
  ] as const) {
    await expect(link).toHaveAttribute('href', path);
    await expect(link).toHaveAttribute('target', '_blank');
    await expect(link).toHaveAttribute('rel', 'noopener noreferrer');
    const opened = page.waitForEvent('popup');
    await link.press('Enter');
    const tab = await opened;
    await expect(tab).toHaveURL(new URL(path, page.url()).href);
    await expect(new LegalDocument(tab).title).toHaveText(heading);
    expect(await tab.evaluate(() => window.opener === null && document.referrer === '')).toBe(true);
    await tab.close();
    await expect(page).toHaveURL('/sign-up?return=%2Fplans');
  }
  expect(screen.starts).toEqual([]);
});

test('sign-in shows no privacy line and links to sign-up', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve();
  await screen.open('sign-in');
  await expect(screen.lead).toHaveText(
    'Sign in with the Google account you signed up with. Today’s picks are waiting.',
  );
  await expect(screen.google).toHaveAccessibleName('Sign in with Google');
  await expect(screen.switchPrompt).toHaveText('New to Oggio? Sign up');
  await expect(screen.privacyLine).toHaveCount(0);
  await expect(screen.agreement).toHaveCount(0);
  await expect(screen.alert).toHaveCount(0);
  expect(await screen.accessibilityIssues()).toEqual([]);
  await screen.link('Sign up').click();
  await expect(page).toHaveURL(/\/sign-up$/);
});

test('a browser that holds a household sees the same pages, which never read it', async ({
  page,
  baseURL,
  context,
}) => {
  const screen = new SignInPage(page);
  await screen.serve();
  const cookie = { name: '__Host-oggio', value: 'A'.repeat(64) };
  await context.addCookies([
    {
      ...cookie,
      domain: new URL(baseURL!).hostname,
      path: '/',
      secure: true,
      httpOnly: true,
      sameSite: 'Lax',
    },
  ]);
  await page.route('**/api/household', (route) => route.fulfill({ json: household() }));
  const unexpected: string[] = [];
  page.on('request', (request) => {
    const { origin, pathname } = new URL(request.url());
    if (origin !== baseURL || /^\/api\/(account|household)\b/.test(pathname))
      unexpected.push(origin + pathname);
  });
  for (const [mode, title] of [
    ['sign-up', 'Get a pick for your family, every day'],
    ['sign-in', 'Welcome back'],
  ] as const) {
    await screen.open(mode);
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(title);
    await expect(page.getByRole('main')).not.toContainText(/household|Maya|Luca/i);
    expect(await context.cookies(baseURL)).toContainEqual(expect.objectContaining(cookie));
  }
  // Nothing is said about a household until Google has answered (L2-160).
  expect(unexpected).toEqual([]);
});

test('the button waits for Google once, then a closed window returns to a ready page', async ({
  page,
}) => {
  const screen = new SignInPage(page);
  let answer = () => {};
  await screen.serve({
    start: (route) =>
      new Promise<void>((done) => {
        answer = () => void route.fulfill({ json: { url: '/sign-in?state=cancelled' } }).then(done);
      }),
  });
  await screen.open('sign-in', '?return=%2Faccount');
  await screen.google.focus();
  await page.keyboard.press('Enter');
  await expect(screen.google).toHaveAccessibleName('Waiting for Google…');
  await expect(screen.google).toBeDisabled();
  await expect(screen.google).toHaveAttribute('aria-busy', 'true');
  await expect(screen.google).toHaveCSS('cursor', 'progress');
  // A spinner stands where the G was, and the other mode stays one step away.
  await expect(screen.google.locator('.auth__spinner')).toBeVisible();
  await expect(screen.google.locator('.auth__g')).toHaveCount(0);
  await expect(screen.link('Sign up')).toHaveAttribute('href', '/sign-up?return=%2Faccount');
  await expect(screen.status.filter({ hasText: 'Waiting for Google' })).toHaveCount(1);
  // Focus stays on the busy control. Neither a repeated key nor a click can start it twice.
  await expect(screen.google).toBeFocused();
  await page.keyboard.press('Enter');
  await page.keyboard.press('Space');
  await screen.google.click({ force: true });
  expect(screen.starts).toEqual([{ mode: 'sign-in', returnTo: '/account', another: false }]);
  answer();
  // Google sends the browser back by redirect. Here it comes back as a closed window.
  await expect(page).toHaveURL(/state=cancelled/);
  await expect(screen.alert).toHaveText(cancelled);
  await expect(screen.alert).toHaveClass(/alert--danger/);
  await expect(screen.alert.locator('og-icon')).toBeVisible();
  await expect(screen.google).toBeEnabled();
  await expect(screen.google).toHaveAccessibleName('Sign in with Google');
  expect(await screen.accessibilityIssues()).toEqual([]);
});

test('switching modes while waiting ignores the first attempt’s late answer', async ({ page }) => {
  const screen = new SignInPage(page);
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  await screen.serve({
    start: async (route) => {
      await held;
      await route.fulfill({ json: { url: '/sign-in?state=cancelled' } });
    },
  });
  await screen.open('sign-in', '?return=%2Fplans');
  await screen.google.press('Enter');
  await expect(screen.google).toHaveAttribute('aria-busy', 'true');
  await screen.link('Sign up').press('Enter');
  await expect(screen.google).toHaveAccessibleName('Sign up with Google');
  const finished = page.waitForEvent('requestfinished', (request) =>
    request.url().endsWith('/api/auth/google/start'),
  );
  release();
  await finished;
  expect(await screen.accessibilityIssues()).toEqual([]);
  await expect(page).toHaveURL('/sign-up?return=%2Fplans');
  await expect(screen.alert).toHaveCount(0);
});

test('Back from Google returns to a ready page that says the window closed', async ({ page }) => {
  const screen = new SignInPage(page);
  // Google's page is served here, so the browser really leaves and comes back.
  await page.route('https://accounts.google.com/**', (route) =>
    route.fulfill({
      contentType: 'text/html',
      body: '<title>Google</title><h1>Choose an account</h1>',
    }),
  );
  await screen.serve({
    start: (route) =>
      route.fulfill({ json: { url: 'https://accounts.google.com/o/oauth2/v2/auth' } }),
  });
  await screen.open('sign-in', '?return=%2Faccount');
  await screen.google.click();
  await expect(page.getByRole('heading', { name: 'Choose an account' })).toBeVisible();
  expect(page.context().pages()).toHaveLength(1);
  await page.goBack();
  await expect(page).toHaveURL(/\/sign-in\?return=%2Faccount$/);
  await expect(screen.alert).toHaveText(cancelled);
  await expect(screen.google).toBeEnabled();
  await expect(screen.google).toHaveAccessibleName('Sign in with Google');
  await expect(screen.google).toBeFocused();
  // It says so once: the same page loaded again is simply ready.
  await page.reload();
  await expect(screen.google).toBeEnabled();
  await expect(screen.alert).toHaveCount(0);
});

test('a page the browser kept while Google was open stops waiting when it returns', async ({
  page,
}) => {
  const screen = new SignInPage(page);
  let release = () => {};
  await screen.serve({
    start: (route) =>
      new Promise<void>((done) => {
        release = () => void route.abort().then(done);
      }),
  });
  await screen.open('sign-up');
  await screen.google.click();
  await expect(screen.google).toHaveAccessibleName('Waiting for Google…');
  // The browser restores a kept page as it was left, and says so with this event.
  await page.evaluate(() =>
    window.dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true })),
  );
  await expect(screen.alert).toHaveText(cancelled);
  await expect(screen.google).toBeEnabled();
  await expect(screen.google).toHaveAccessibleName('Sign up with Google');
  await expect(screen.google).toBeFocused();
  release();
});

for (const [state, words] of [
  ['cancelled', cancelled],
  ['error', 'Google sign-in didn’t finish. Please try again.'],
  ['failing', failing],
  ['limited', limited],
] as const) {
  test(`an attempt that ends as ${state} says so once and can be tried again`, async ({ page }) => {
    const screen = new SignInPage(page);
    await screen.serve({ start: (route) => route.fulfill({ status: 429, json: {} }) });
    await screen.open('sign-up', '?state=' + state);
    await expect(screen.alert).toHaveText(words);
    await expect(screen.alert).toHaveCount(1);
    await expect(screen.google).toBeEnabled();
    // Back from Google, the button has the focus it had when the visitor left.
    await expect(screen.google).toBeFocused();
    expect(await screen.accessibilityIssues()).toEqual([]);
    // Trying again replaces the message. This time the limit answers.
    await screen.google.click();
    await expect(screen.alert).toHaveText(limited);
    await expect(screen.google).toBeEnabled();
    await expect(screen.google).toBeFocused();
    // Switching mode clears it.
    await screen.link('Sign in').click();
    await expect(screen.alert).toHaveCount(0);
  });
}

for (const status of [500, 503]) {
  test(`a temporary ${status} shows only Oggio’s message and allows a retry`, async ({ page }) => {
    const screen = new SignInPage(page);
    await screen.serve({
      start: (route) =>
        screen.starts.length === 1
          ? route.fulfill({ status, json: { detail: 'Private diagnostic' } })
          : route.fulfill({ json: { url: '/sign-in?state=cancelled' } }),
    });
    await screen.open('sign-in');
    await screen.google.press('Enter');
    await expect(screen.alert).toHaveText(failing);
    await expect(screen.google).toBeEnabled();
    await expect(screen.google).toBeFocused();
    await page.keyboard.press('Space');
    await expect(screen.alert).toHaveText(cancelled);
    expect(screen.starts).toHaveLength(2);
  });
}

for (const [status, words] of [
  [429, limited],
  [503, failing],
] as const) {
  test(`choosing another Google account after a ${status} is keyboard accessible`, async ({
    page,
  }) => {
    const screen = new SignInPage(page);
    await screen.serve({
      pendingEmail: 'maya@example.com',
      start: (route) => route.fulfill({ status, json: {} }),
    });
    await screen.open('sign-in', '?state=no-account');
    await expect(screen.accept).toBeVisible();
    await screen.google.press('Enter');
    await expect(screen.alert).toHaveText(words);
    await expect(screen.google).toHaveAccessibleName('Use another Google account');
    await expect(screen.google).toBeEnabled();
    await expect(screen.google).toBeFocused();
    await expect(screen.accept).toBeEnabled();
    expect(screen.starts).toEqual([
      { mode: 'sign-in', returnTo: null, another: true, pendingVersion },
    ]);
  });
}

test('a 503 disables sign-in only if the configuration changed', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve({
    start: async (route) => {
      await page.route('**/api/auth/state', (state) =>
        state.fulfill({ json: { configured: false, pendingEmail: null } }),
      );
      await route.fulfill({ status: 503, json: {} });
    },
  });
  await screen.open('sign-up');
  await screen.google.press('Enter');
  await expect(screen.alert).toHaveText(
    'Google sign-in isn’t available yet. You can keep using Oggio without an account.',
  );
  await expect(screen.google).toBeDisabled();
  await screen.back.focus();
  await expect(screen.back).toBeFocused();
});

test('with sign-in switched off the button is disabled and Back still works', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve({ configured: false });
  await screen.open('sign-in');
  await expect(screen.alert).toHaveText(
    'Google sign-in isn’t available yet. You can keep using Oggio without an account.',
  );
  await expect(screen.google).toBeDisabled();
  expect(await screen.accessibilityIssues()).toEqual([]);
  await page.route('**/api/household', (route) => route.fulfill({ status: 401, json: {} }));
  await screen.back.click();
  await expect(page).toHaveURL(/\/$/);
});

test('a sign-in with no account offers that email or another Google account', async ({ page }) => {
  const screen = new SignInPage(page);
  const email = 'maya.rossi@gmail.com';
  await screen.serve({ pendingEmail: email });
  let accepted = 0;
  await page.route('**/api/auth/pending/accept', (route) => {
    accepted++;
    return route.fulfill({ json: { next: '/explore' } });
  });
  await screen.open('sign-in', '?state=no-account');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(
    'No Oggio account for that email yet',
  );
  await expect(screen.lead).toHaveText(
    `${email} hasn’t signed up. Start a new household with it, or try the Google account you used before.`,
  );
  await expect(screen.lead.locator('strong')).toHaveText(email);
  await expect(screen.main.locator('og-icon[name="user-x"]')).toBeVisible();
  await expect(screen.privacyLine).toHaveCount(0);
  await expect(screen.agreement).toHaveCount(0);
  await expect(screen.switchPrompt).toHaveCount(0);
  await expect(screen.accept).toHaveText('Sign up with ' + email);
  await expect(screen.google).toHaveAccessibleName('Use another Google account');
  await expect(screen.link('Sign up')).toHaveCount(0);
  expect(await screen.accessibilityIssues()).toEqual([]);
  // Another account drops the identity and asks Google for its account chooser.
  await screen.google.click();
  await expect(page).toHaveURL(/state=cancelled/);
  expect(screen.starts).toEqual([
    { mode: 'sign-in', returnTo: null, another: true, pendingVersion },
  ]);
  // "Sign up with {email}" needs no second trip to Google.
  await screen.open('sign-in', '?state=no-account');
  await screen.accept.click();
  await expect(page).toHaveURL(/\/explore$/);
  expect(accepted).toBe(1);
  expect(screen.starts).toHaveLength(1);
  // Either choice is a choice: the page never asked to forget the identity on its way out.
  expect(screen.discards).toBe(0);
});

test('the choice expires after the time Google’s verified email has left on the server', async ({
  page,
}) => {
  const screen = new SignInPage(page);
  const email = 'maya@example.com';
  await screen.serve({ pendingEmail: email, pendingExpiresInMs: 30_000 });
  await page.clock.install();
  await screen.open('sign-in', '?state=no-account&return=%2Fplans');
  await expect(screen.accept).toBeVisible();
  await page.clock.fastForward(25_000);
  await expect(screen.accept).toBeVisible();
  await page.clock.fastForward(5_000);
  await expect(screen.title).toHaveText('Welcome back');
  await expect(screen.main).not.toContainText(email);
  await expect(screen.google).toBeFocused();
  await expect(screen.link('Sign up')).toHaveAttribute('href', '/sign-up?return=%2Fplans');
  expect(screen.starts).toEqual([]);
});

test('Back before the pending reply only discards the original choice when the reply arrives', async ({
  page,
}) => {
  const screen = new SignInPage(page);
  await screen.serve();
  await page.route('**/api/household', (route) => route.fulfill({ status: 401, json: {} }));
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route('**/api/auth/state', async (route) => {
    await held;
    await route.fulfill({
      json: {
        configured: true,
        pendingEmail: 'maya@example.com',
        pendingExpiresInMs: 30_000,
        pendingVersion,
      },
    });
  });
  await screen.open('sign-in', '?state=no-account');
  await screen.back.press('Enter');
  await expect(page).toHaveURL('/');
  expect(screen.discards).toBe(0);
  release();
  await expect.poll(() => screen.discarded).toEqual([{ pendingVersion }]);
});

test('a pending email without a version never offers an unbound choice', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve({ pendingEmail: 'maya@example.com', version: null });
  const read = page.waitForResponse('**/api/auth/state');
  await screen.open('sign-in', '?state=no-account');
  await (await read).finished();
  expect(await screen.accessibilityIssues()).toEqual([]);
  await expect(screen.title).toHaveText('Welcome back');
  await expect(screen.main).not.toContainText('maya@example.com');
  await screen.link('Sign up').press('Enter');
  await expect(screen.google).toHaveAccessibleName('Sign up with Google');
  expect(screen.discards).toBe(0);
});

for (const action of ['accept', 'replace', 'discard']) {
  test('a stale tab cannot ' + action + ' a newer Google choice', async ({ page, context }) => {
    const first = new SignInPage(page);
    const second = new SignInPage(await context.newPage());
    const latest = 'B'.repeat(64);
    await first.serve({
      pendingEmail: 'maya@example.com',
      start: (route) => route.fulfill({ status: 410, json: {} }),
    });
    await first.open('sign-in', '?state=no-account');
    await expect(first.accept).toHaveText('Sign up with maya@example.com');
    await second.serve({ pendingEmail: 'robin@example.com', version: latest });
    await second.open('sign-in', '?state=no-account');
    await expect(second.accept).toHaveText('Sign up with robin@example.com');
    const exposed = await page.evaluate(() =>
      [
        location.href,
        document.documentElement.outerHTML,
        document.cookie,
        JSON.stringify(history.state),
        JSON.stringify(localStorage),
        JSON.stringify(sessionStorage),
      ].join(' '),
    );
    expect(exposed).not.toContain(pendingVersion);
    if (action === 'discard') {
      await page.evaluate(() => window.dispatchEvent(new PageTransitionEvent('pagehide')));
      await expect.poll(() => first.discarded).toEqual([{ pendingVersion }]);
    } else {
      let accepted: unknown;
      await page.route('**/api/auth/pending/accept', (route) => {
        accepted = route.request().postDataJSON();
        return route.fulfill({ status: 410, json: {} });
      });
      await (action === 'accept' ? first.accept : first.google).press('Enter');
      if (action === 'accept') await expect.poll(() => accepted).toEqual({ pendingVersion });
      else
        await expect
          .poll(() => first.starts)
          .toEqual([{ mode: 'sign-in', returnTo: null, another: true, pendingVersion }]);
      await expect(first.alert).toHaveText('Google sign-in didn’t finish. Please try again.');
      await expect(first.google).toBeFocused();
      await expect(first.main).not.toContainText(/maya|robin/i);
    }
    await expect(second.accept).toHaveText('Sign up with robin@example.com');
    await second.page.close();
  });
}

test('restoring a cached page never restores the expired email or its choice', async ({ page }) => {
  const screen = new SignInPage(page);
  const email = 'maya@example.com';
  await screen.serve({ pendingEmail: email, pendingExpiresInMs: 30_000 });
  await page.clock.install();
  await screen.open('sign-in', '?state=no-account');
  await expect(screen.accept).toBeVisible();
  await page.evaluate(() =>
    window.dispatchEvent(new PageTransitionEvent('pagehide', { persisted: true })),
  );
  await expect.poll(() => screen.discards).toBe(1);
  await page.clock.fastForward(31_000);
  await page.evaluate(() =>
    window.dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true })),
  );
  await expect(screen.title).toHaveText('Welcome back');
  await expect(screen.main).not.toContainText(email);
  await expect(screen.accept).toHaveCount(0);
  await expect(screen.google).toBeEnabled();
  expect(screen.discards).toBe(1);
});

test('leaving the no-account choice unmade forgets what Google sent', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve({ pendingEmail: 'maya.rossi@gmail.com' });
  await page.route('**/api/household', (route) => route.fulfill({ status: 401, json: {} }));
  // Back, in the page.
  await screen.open('sign-in', '?state=no-account');
  await expect(screen.accept).toBeVisible();
  await screen.back.click();
  await expect(page).toHaveURL(/\/$/);
  await expect.poll(() => screen.discards).toBe(1);
  // The browser's own Back, another address or a closed tab: the page is told as it leaves.
  await screen.open('sign-in', '?state=no-account');
  await expect(screen.accept).toBeVisible();
  await page.evaluate(() => window.dispatchEvent(new PageTransitionEvent('pagehide')));
  await expect.poll(() => screen.discards).toBe(2);
  // Nothing is held any more, so the usual page shows.
  await expect(screen.accept).toHaveCount(0);
  await expect(screen.google).toHaveAccessibleName('Sign in with Google');
  // The wordmark leaves too.
  await screen.open('sign-in', '?state=no-account');
  await expect(screen.accept).toBeVisible();
  await screen.home.click();
  await expect(page).toHaveURL(/\/$/);
  await expect.poll(() => screen.discards).toBe(3);
});

test('finishing a sign-up never waits past fifteen seconds', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve({ pendingEmail: 'maya.rossi@gmail.com' });
  // The server never answers.
  let choices = 0;
  await page.route('**/api/auth/pending/accept', () => {
    choices++;
    return new Promise<void>(() => {});
  });
  await page.clock.install();
  await screen.open('sign-in', '?state=no-account');
  // The button's words change while it waits, so find it by its place.
  const signUp = page.locator('.auth__actions').getByRole('button').first();
  await screen.accept.click();
  await expect(signUp).toHaveAccessibleName('Signing you in…');
  await expect(signUp).toBeDisabled();
  await expect(signUp).toHaveAttribute('aria-busy', 'true');
  await expect(signUp).toHaveCSS('cursor', 'progress');
  await expect(signUp).toBeFocused();
  await expect(screen.status).toHaveText('Signing you in');
  await expect(screen.google).toBeDisabled();
  await page.keyboard.press('Enter');
  await page.keyboard.press('Space');
  await page.clock.fastForward(14_000);
  await expect(screen.alert).toHaveCount(0);
  expect(choices).toBe(1);
  await page.clock.fastForward(1_000);
  await expect(screen.alert).toHaveText('Google sign-in didn’t finish. Please try again.');
  // The usual page is back, with a ready button that has the focus.
  await expect(screen.title).toHaveText('Welcome back');
  await expect(screen.google).toBeEnabled();
  await expect(screen.google).toBeFocused();
});

test('the no-account state never shows once the identity is gone, or on sign-up', async ({
  page,
}) => {
  const screen = new SignInPage(page);
  await screen.serve({ pendingEmail: null });
  await screen.open('sign-in', '?state=no-account');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Welcome back');
  await screen.serve({ pendingEmail: 'maya.rossi@gmail.com' });
  await screen.open('sign-up', '?state=no-account');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(
    'Get a pick for your family, every day',
  );
});

test('the pick Welcome features shows beside the page only on a wide screen', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve();
  const photos: string[] = [];
  page.on('request', (request) => {
    if (request.url().includes('charlie-brown')) photos.push(request.url());
  });
  await screen.open('sign-in');
  await expect(screen.google).toBeVisible();
  await expect(screen.aside).toHaveCount(0);
  expect(photos).toEqual([]);
  await page.setViewportSize({ width: 1280, height: 800 });
  await expect(screen.aside).toHaveText(
    /Today’s pick near Toronto\s*Charlie Brown Christmas\s*2:00 PM – 3:30 PM · Hugh’s Room Live · From \$16\.37/,
  );
  await expect(screen.aside).toHaveAttribute('aria-hidden', 'true');
  await expect(screen.aside.getByRole('link')).toHaveCount(0);
  expect(await screen.accessibilityIssues()).toEqual([]);
});

test('the page is one centred column on a phone and shares the screen from 992 px', async ({
  page,
}) => {
  const screen = new SignInPage(page);
  await screen.serve();
  const column = page.locator('.auth__content');
  const box = async () => (await column.boundingBox())!;
  await page.setViewportSize({ width: 360, height: 780 });
  await screen.open('sign-up');
  // XS: 20 px at each side, and the Google button as wide as the column and 48 px high.
  const button = (await screen.google.boundingBox())!;
  expect([button.x, button.width, button.height]).toEqual([20, 320, 48]);
  await expect(screen.aside).toHaveCount(0);
  // The column is centred in the space under the header.
  const header = (await page.locator('.auth__header').boundingBox())!;
  const first = (await screen.title.boundingBox())!;
  const last = (await screen.link('Sign in').boundingBox())!;
  expect(first.y - (header.y + header.height)).toBeGreaterThan(40);
  expect(last.y + last.height).toBeLessThan(780 - 40);
  // SM and MD: the column stays 420 px wide and centred.
  for (const width of [600, 800]) {
    await page.setViewportSize({ width, height: 900 });
    const { x, width: wide } = await box();
    expect([width, wide, x]).toEqual([width, 420, (width - 420) / 2]);
  }
  // LG: the pick takes 46% of the page beside the column, and at most 720 px from XL.
  for (const [width, aside] of [
    [1000, 460],
    [1280, 588.8],
    [1700, 720],
  ]) {
    await page.setViewportSize({ width, height: 900 });
    const pick = (await screen.aside.boundingBox())!;
    expect([width, Math.round(pick.width * 10) / 10]).toEqual([width, aside]);
    expect(Math.round(pick.x + pick.width)).toBe(width);
    const { x, width: wide } = await box();
    expect(wide).toBe(420);
    expect(Math.round(x + wide / 2)).toBe(Math.round((width - pick.width) / 2));
  }
  await expect(page.locator('.auth__photo')).toHaveCSS('border-radius', '28px');
});

test('on a short screen the content scrolls under the header', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve({ pendingEmail: 'maya.rossi@gmail.com' });
  await page.setViewportSize({ width: 360, height: 420 });
  await screen.open('sign-in', '?state=no-account');
  await expect(screen.accept).toBeVisible();
  const header = page.locator('.auth__header');
  const top = (await header.boundingBox())!.y;
  await screen.google.scrollIntoViewIfNeeded();
  await expect(screen.google).toBeInViewport({ ratio: 0.99 });
  // The page itself never scrolls, so the header and Back stay where they were.
  expect((await header.boundingBox())!.y).toBe(top);
  expect(await page.evaluate(() => scrollY)).toBe(0);
  await expect(screen.back).toBeInViewport({ ratio: 1 });
});

test('every control is a 44 px target, reached in page order', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve();
  await page.setViewportSize({ width: 360, height: 780 });
  await screen.open('sign-up');
  const controls = {
    'Back to oggio.app': screen.home,
    Back: screen.back,
    'Sign up with Google': screen.google,
    'Sign in': screen.link('Sign in'),
    'terms (opens in a new tab)': screen.terms,
    'privacy policy (opens in a new tab)': screen.privacy,
  };
  for (const [name, control] of Object.entries(controls)) {
    const target = (await control.boundingBox())!;
    expect(Math.min(target.width, target.height), name).toBeGreaterThanOrEqual(44);
  }
  for (const name of ['Skip to content', ...Object.keys(controls)]) {
    await page.keyboard.press('Tab');
    await expect(page.locator(':focus')).toHaveAccessibleName(name);
  }
  // Space starts one attempt, as Enter does.
  await screen.google.focus();
  await page.keyboard.press('Space');
  await expect(page).toHaveURL(/state=cancelled/);
  expect(screen.starts).toHaveLength(1);
});

test('with reduced motion a still mark stands in for the spinner', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve({ start: () => new Promise<void>(() => {}) });
  for (const reducedMotion of ['no-preference', 'reduce'] as const) {
    const still = reducedMotion === 'reduce';
    await page.emulateMedia({ reducedMotion });
    await screen.open('sign-in');
    await screen.google.click();
    await expect(screen.google).toHaveAttribute('aria-busy', 'true');
    await expect(screen.google.locator('.auth__spinner')).toBeVisible({ visible: !still });
    await expect(screen.google.locator('.auth__dots')).toBeVisible({ visible: still });
    // Neither is read out: the button's name is its words.
    await expect(screen.google).toHaveAccessibleName('Waiting for Google…');
    // The spinner turns, and with reduced motion nothing on the button moves.
    const turning = await screen.google.evaluate((button) =>
      button.getAnimations({ subtree: true }).filter((motion) => motion.playState === 'running'),
    );
    expect(turning).toHaveLength(still ? 0 : 1);
  }
});
