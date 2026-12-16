// Acceptance Test
// Traces to: L2-080, L2-086, L2-087, L2-113, L2-114, L2-119
// Description: Sign in, navigate, change the theme and end an admin session.
import { expect, test } from '../fixtures/admin';

for (const width of [320, 390, 767, 768, 1024, 1280]) {
  test(`navigates all five destinations by keyboard at ${width}px`, async ({ shell }) => {
    await shell.open('/events');
    await shell.fit(width);
    const labels = ['Events', 'Sources', 'Carousels', 'Home page', 'Admins'] as const;
    await expect(shell.destinations).toHaveText([...labels]);
    for (const label of [...labels.slice(1), 'Events'] as const) {
      await shell.navigateByKeyboard(label);
      await expect(shell.title).toHaveText(label);
      await expect(shell.title).toBeFocused();
      await expect(shell.current).toHaveText(label);
      await expect(shell.brand).toBeVisible();
      await expect(shell.badge).toBeVisible();
      await expect(shell.destination(label)).toBeInViewport({ ratio: 1 });
      await shell.fit(width);
    }
  });
}

for (const width of [320, 390, 767]) {
  test(`keeps the brand and account in view while scrolling at ${width}px`, async ({ shell }) => {
    await shell.open('/events');
    await shell.fitShort(width);
    await expect(shell.title).toBeVisible();
    await shell.scrollToBottom();
    expect(await shell.topBarTop()).toBe(0);
    await expect(shell.brand).toBeInViewport({ ratio: 1 });
    await expect(shell.account).toBeInViewport({ ratio: 1 });
    await shell.openAccount();
    await expect(shell.accountPanel).toBeInViewport();
  });
}

test('guards deep links, shows the public pick and waits for Google before loading events', async ({
  api,
  shell,
  signIn,
}) => {
  api.session.me = null;
  await shell.open('/events/seashore/images');
  await signIn.expectPath('/sign-in');
  await expect(signIn.title).toHaveText('Sign in to manage Oggio');
  await expect(signIn.google).toBeEnabled();
  expect(api.requests).not.toContain('GET /api/admin/events');
  await signIn.fit(360);
  await signIn.checkAccessibility();
  await expect(signIn.preview).toBeHidden();
  await signIn.fit(1280);
  await expect(signIn.event).toHaveText('Seashore safari');
  await expect(signIn.cover).toHaveAccessibleName('Family at the rock pools');
  await signIn.checkAccessibility();
  await api.deferGoogle();
  await signIn.continueByKeyboard();
  await expect(signIn.waiting).toBeDisabled();
  await signIn.reload();
  await signIn.continueWithGoogle();
  await expect(shell.title).toHaveText('Events');
  await expect(shell.text('Seashore safari')).toBeVisible();
});

test('explains denied and failed sign-in, disabled Google access and retry on session failure', async ({
  api,
  signIn,
}) => {
  Object.assign(api.session, { me: null, deniedEmail: 'guest@example.org' });
  await signIn.visit('denied');
  await expect(signIn.title).toHaveText('This account isn’t an admin');
  await expect(signIn.text('guest@example.org')).toBeVisible();
  await expect(signIn.switchAccount).toBeEnabled();
  await signIn.checkAccessibility();
  await signIn.visit('error');
  await expect(signIn.alert).toContainText('Google sign-in didn’t finish');
  api.session.configured = false;
  await signIn.visit();
  await expect(signIn.google).toBeDisabled();
  await expect(signIn.unconfigured).toBeVisible();
  api.session.configured = true;
  await api.failNext('session');
  await signIn.visit();
  await expect(signIn.alert).toContainText('Couldn’t check your account');
  await signIn.retry();
  await expect(signIn.google).toBeEnabled();
});

test('keeps Google disabled while checking the account and shows the original pick without a selection', async ({
  api,
  signIn,
}) => {
  api.session.me = null;
  api.data.events = [];
  await signIn.fit(1280);
  const release = await api.hold('session');
  try {
    await signIn.visit();
    await expect(signIn.google).toBeDisabled();
    await expect(signIn.event).toHaveText('Charlie Brown Christmas');
    await expect(signIn.cover).toHaveAttribute('src', '/images/charlie-brown-christmas.jpg');
    expect(api.requests).not.toContain('GET /api/admin/google');
  } finally {
    release();
  }
  await expect(signIn.google).toBeEnabled();
});

test('lets a denied visitor switch to an invited editor and skips sign-in on return', async ({
  api,
  signIn,
  shell,
}) => {
  api.session.me = null;
  api.googleAccount = api.members[1];
  await signIn.visit('denied');
  await expect(signIn.text('This account')).toBeVisible();
  await signIn.useAnotherAccount();
  await shell.expectPath('/events');
  await expect(shell.title).toHaveText('Events');
  await signIn.visit();
  await shell.expectPath('/events');
  await expect(shell.title).toHaveText('Events');
  expect(api.requests.filter((request) => request === 'GET /api/admin/google')).toHaveLength(1);
});

for (const theme of ['light', 'dark'] as const) {
  test(`recovers from rejected accounts with the keyboard in the ${theme} theme`, async ({
    api,
    shell,
    signIn,
  }) => {
    api.session.me = null;
    api.rejectGoogle('guest@example.org', 'other@example.org');
    await signIn.useTheme(theme);
    await shell.open('/admins');
    await signIn.expectPath('/sign-in');
    await signIn.continueByKeyboard();
    for (const email of ['guest@example.org', 'other@example.org']) {
      await signIn.expectPath('/sign-in?state=denied');
      await expect(signIn.title).toHaveText('This account isn’t an admin');
      await expect(signIn.text(email)).toBeVisible();
      await expect(shell.navigation).toHaveCount(0);
      expect(api.privateRequests).toEqual([]);
      await signIn.checkAccessibility();
      await signIn.useAnotherAccountByKeyboard();
    }
    await shell.expectPath('/events');
    await expect(shell.title).toHaveText('Events');
  });

  test(`has no accessibility issues in any sign-in state in the ${theme} theme`, async ({
    api,
    signIn,
  }) => {
    // Sixteen full scans in one test.
    test.slow();
    api.session.me = null;
    await signIn.useTheme(theme);
    const check = async () => {
      for (const width of [390, 1280]) {
        await signIn.fit(width);
        await signIn.checkAccessibility();
      }
    };
    const release = await api.hold('session');
    await signIn.visit();
    await expect(signIn.google).toBeDisabled();
    await check();
    release();
    await expect(signIn.google).toBeEnabled();
    await check();
    await signIn.visit('error');
    await expect(signIn.alert).toContainText('Google sign-in didn’t finish');
    await check();
    await signIn.visit('expired');
    await expect(signIn.status).toContainText('Your session ended');
    await check();
    await signIn.visit('signed-out');
    await expect(signIn.status).toContainText('You’re signed out');
    await check();
    await api.deferGoogle();
    await signIn.continueWithGoogle();
    await expect(signIn.waiting).toBeDisabled();
    await check();
    await api.failNext('session');
    await signIn.visit();
    await expect(signIn.alert).toContainText('Couldn’t check your account');
    await check();
    api.session.configured = false;
    await signIn.visit();
    await expect(signIn.unconfigured).toBeVisible();
    await check();
  });
}

test('signs in again after expiry and keeps private views closed on Back after signing out', async ({
  api,
  shell,
  signIn,
}) => {
  await shell.open('/events');
  await expect(shell.text('Seashore safari')).toBeVisible();
  api.session.me = null;
  await shell.navigate('Admins');
  await signIn.expectPath('/sign-in?state=expired');
  await signIn.continueWithGoogle();
  await shell.expectPath('/events');
  await shell.navigate('Admins');
  await expect(shell.text('tom@example.org')).toBeVisible();
  await shell.openAccount();
  await shell.signOut();
  await signIn.expectPath('/sign-in?state=signed-out');
  const before = api.privateRequests.length;
  await signIn.goBack();
  await expect(signIn.title).toHaveText('Sign in to manage Oggio');
  await expect(shell.navigation).toHaveCount(0);
  await expect(shell.text('tom@example.org')).toHaveCount(0);
  expect(api.privateRequests).toHaveLength(before);
});

test('fails closed when a protected route cannot load a session and recovers on retry', async ({
  api,
  signIn,
  shell,
}) => {
  await api.failNext('session');
  await api.failNext('session');
  await shell.open('/admins');
  await signIn.expectPath('/sign-in?state=unavailable');
  await expect(signIn.alert).toContainText('Couldn’t check your account');
  expect(api.requests).not.toContain('GET /api/admin/admins');
  await signIn.retry();
  await shell.expectPath('/events');
  await expect(shell.title).toHaveText('Events');
});

test('expires a session during an authenticated request and removes the private view', async ({
  api,
  shell,
  signIn,
}) => {
  await shell.open('/events');
  await expect(shell.text('Seashore safari')).toBeVisible();
  api.session.me = null;
  await shell.navigate('Admins');
  await signIn.expectPath('/sign-in?state=expired');
  await expect(signIn.status).toContainText('Your session ended');
  await expect(shell.navigation).toHaveCount(0);
  await expect(shell.text('priya@example.org')).toHaveCount(0);
});

for (const width of [390, 1280]) {
  test(
    'navigates, remembers dark mode and signs out at ' + width + 'px',
    async ({ api, shell, signIn }) => {
      await shell.fit(width);
      await shell.open('/');
      await expect(shell.title).toHaveText('Events');
      await expect(shell.destination('Events')).toHaveAttribute('aria-current', 'page');
      if (width < 768) await shell.openAccount();
      await shell.setTheme('Dark');
      await expect(shell.document).toHaveAttribute('data-theme', 'dark');
      await shell.reload();
      await expect(shell.text('Seashore safari')).toBeVisible();
      await expect(shell.document).toHaveAttribute('data-theme', 'dark');
      await shell.checkAccessibility();
      for (const label of ['Carousels', 'Home page', 'Admins', 'Events'] as const) {
        await shell.navigate(label);
        await expect(shell.title).toHaveText(label);
        await expect(shell.destination(label)).toHaveAttribute('aria-current', 'page');
      }
      await shell.openAccount();
      await expect(shell.email).toBeVisible();
      await expect(shell.email).toHaveText('priya@example.org');
      await api.failNext('sign-out');
      await shell.signOut();
      await expect(shell.alert).toContainText('Couldn’t sign out');
      const release = await api.hold('sign-out');
      try {
        await shell.signOut();
        await expect(shell.signOutButton).toBeDisabled();
      } finally {
        release();
      }
      await signIn.expectPath('/sign-in?state=signed-out');
      await expect(signIn.status).toContainText('You’re signed out');
      await shell.open('/admins');
      await expect(shell.title).toHaveText('Sign in to manage Oggio');
    },
  );
}

test('keeps Events active on image deep links, restores focus through history and handles unknown routes', async ({
  shell,
}) => {
  await shell.open('/events/seashore/images');
  await expect(shell.title).toHaveText('Seashore safari');
  await expect(shell.destination('Events')).toHaveAttribute('aria-current', 'page');
  await shell.navigate('Home page');
  await expect(shell.title).toHaveText('Home page');
  await expect(shell.title).toBeFocused();
  await shell.goBack();
  await expect(shell.title).toHaveText('Seashore safari');
  await expect(shell.title).toBeFocused();
  await shell.goForward();
  await expect(shell.destination('Home page')).toHaveAttribute('aria-current', 'page');
  await shell.open('/no-such-screen');
  await shell.expectPath('/events');
  await expect(shell.title).toHaveText('Events');
});

test('offers skip navigation, keyboard access to the account and light, dark and automatic appearance', async ({
  shell,
}) => {
  await shell.fit(768);
  await shell.open('/events');
  await expect(shell.account).toHaveAccessibleName('Account PS Priya Shah priya@example.org');
  await shell.tab();
  await expect(shell.skip).toBeFocused();
  await shell.skipToContent();
  await expect(shell.main).toBeFocused();
  await shell.openAccountByKeyboard();
  await expect(shell.email).toHaveText('priya@example.org');
  await expect(shell.accountPanel).toContainText('Signed in with Google');
  await shell.dismissAccount();
  await expect(shell.accountPanel).toBeHidden();
  await expect(shell.account).toBeFocused();
  await expect(shell.radio('Auto')).toBeChecked();
  await shell.setTheme('Light');
  await expect(shell.document).toHaveAttribute('data-theme', 'light');
  await shell.reload();
  await expect(shell.radio('Light')).toBeChecked();
  await shell.nextTheme('Light');
  await expect(shell.radio('Dark')).toBeChecked();
  await shell.nextTheme('Dark');
  await expect(shell.radio('Auto')).toBeChecked();
  await expect(shell.document).not.toHaveAttribute('data-theme');
  await shell.reload();
  await expect(shell.radio('Auto')).toBeChecked();
  await expect(shell.document).not.toHaveAttribute('data-theme');
});

test('moves appearance into the account panel below 768px and closes it when clicking away', async ({
  shell,
}) => {
  await shell.open('/admins');
  await expect(shell.brand).toBeVisible();
  await expect(shell.badge).toBeVisible();
  for (const width of [320, 390, 768, 1024, 1280]) {
    await shell.fit(width);
    await expect(shell.navigation).toBeInViewport();
    await expect(shell.account).toBeInViewport();
    await expect(shell.appearance).toHaveCount(width < 768 ? 0 : 1);
    await shell.openAccount();
    await expect(shell.accountPanel).toBeInViewport();
    await expect(shell.appearance).toHaveCount(1);
    await expect(shell.accountAppearance).toHaveCount(width < 768 ? 1 : 0);
    await shell.clickOutsideAccount();
    await expect(shell.accountPanel).toBeHidden();
  }
});

for (const width of [767, 768]) {
  test(`changes the theme, returns focus and signs out with the keyboard at ${width}px`, async ({
    shell,
    signIn,
  }) => {
    const phone = width < 768;
    await shell.fit(width);
    await shell.open('/events');
    await shell.openAccountByKeyboard();
    await expect(shell.accountPanel).toBeVisible();
    await expect(shell.email).toHaveText('priya@example.org');
    if (!phone) {
      await shell.dismissAccount();
      await expect(shell.accountPanel).toBeHidden();
      await expect(shell.account).toBeFocused();
    }
    await shell.nextTheme('Auto');
    await expect(shell.radio('Light')).toBeChecked();
    await expect(shell.radio('Light')).toBeFocused();
    await shell.nextTheme('Light');
    await expect(shell.document).toHaveAttribute('data-theme', 'dark');
    if (phone) {
      await expect(shell.accountPanel).toBeVisible();
      await shell.checkAccessibility();
      await shell.dismissAccount();
      await expect(shell.accountPanel).toBeHidden();
      await expect(shell.account).toBeFocused();
    }
    await shell.reload();
    await expect(shell.document).toHaveAttribute('data-theme', 'dark');
    await shell.openAccountByKeyboard();
    await shell.checkAccessibility();
    await shell.signOutByKeyboard();
    await signIn.expectPath('/sign-in?state=signed-out');
  });

  test(`keeps the current destination through image details and history at ${width}px`, async ({
    shell,
  }) => {
    await shell.fit(width);
    await shell.open('/events/seashore/images');
    await expect(shell.destination('Events')).toHaveAttribute('aria-current', 'page');
    await shell.navigateByKeyboard('Admins');
    await expect(shell.destination('Admins')).toHaveAttribute('aria-current', 'page');
    await expect(shell.destination('Events')).not.toHaveAttribute('aria-current');
    await shell.goBack();
    await expect(shell.title).toHaveText('Seashore safari');
    await expect(shell.destination('Events')).toHaveAttribute('aria-current', 'page');
    await expect(shell.destination('Admins')).not.toHaveAttribute('aria-current');
    await expect(shell.navigation).toBeInViewport({ ratio: 1 });
  });
}

test('follows the device on Auto and keeps its own choice apart from the family app', async ({
  api,
  shell,
}) => {
  await api.stubFamilySite();
  await shell.fit(1280);
  await shell.useDeviceTheme('light');
  await shell.open('/admins');
  const light = await shell.headingColour();
  await shell.setTheme('Dark');
  await expect.poll(() => shell.headingColour()).not.toBe(light);
  const dark = await shell.headingColour();
  await shell.openFamilySite();
  await expect(shell.title).toBeVisible();
  await expect(shell.document).not.toHaveAttribute('data-theme');
  await shell.open('/admins');
  await expect(shell.document).toHaveAttribute('data-theme', 'dark');
  await expect(shell.radio('Dark')).toBeChecked();
  await shell.setTheme('Auto');
  await shell.reload();
  await expect(shell.radio('Auto')).toBeChecked();
  await expect.poll(() => shell.headingColour()).toBe(light);
  await shell.useDeviceTheme('dark');
  await expect.poll(() => shell.headingColour()).toBe(dark);
  await shell.setTheme('Light');
  await expect.poll(() => shell.headingColour()).toBe(light);
  await shell.reload();
  await expect.poll(() => shell.headingColour()).toBe(light);
});
