// Acceptance Test
// Traces to: L2-113, L2-114, L2-119
// Description: Sign in, navigate, change the theme and end an admin session.
import { expect, test } from '../fixtures/admin';

test('guards deep links, shows the public pick and waits for Google before loading events', async ({
  api,
  admin,
  signIn,
}) => {
  api.session.me = null;
  await admin.open('/events/seashore/images');
  await signIn.expectPath('/sign-in');
  await expect(admin.title).toHaveText('Sign in to manage Oggio');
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
  await expect(admin.title).toHaveText('Events');
  await expect(admin.text('Seashore safari')).toBeVisible();
});

test('explains denied and failed sign-in, disabled Google access and retry on session failure', async ({
  api,
  admin,
  signIn,
}) => {
  Object.assign(api.session, { me: null, deniedEmail: 'guest@example.org' });
  await signIn.visit('denied');
  await expect(admin.title).toHaveText('This account isn’t an admin');
  await expect(admin.text('guest@example.org')).toBeVisible();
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
  admin,
}) => {
  api.session.me = null;
  api.googleAccount = api.members[1];
  await signIn.visit('denied');
  await expect(signIn.text('This account')).toBeVisible();
  await signIn.useAnotherAccount();
  await admin.expectPath('/events');
  await expect(admin.title).toHaveText('Events');
  await signIn.visit();
  await admin.expectPath('/events');
  await expect(admin.title).toHaveText('Events');
  expect(api.requests.filter((request) => request === 'GET /api/admin/google')).toHaveLength(1);
});

test('fails closed when a protected route cannot load a session and recovers on retry', async ({
  api,
  signIn,
  admin,
}) => {
  await api.failNext('session');
  await api.failNext('session');
  await admin.open('/admins');
  await signIn.expectPath('/sign-in?state=unavailable');
  await expect(signIn.alert).toContainText('Couldn’t check your account');
  expect(api.requests).not.toContain('GET /api/admin/admins');
  await signIn.retry();
  await admin.expectPath('/events');
  await expect(admin.title).toHaveText('Events');
});

test('expires a session during an authenticated request and removes the private view', async ({
  api,
  admin,
  page,
}) => {
  await admin.open('/events');
  await expect(admin.text('Seashore safari')).toBeVisible();
  api.session.me = null;
  await admin.link('Admins').click();
  await expect(page).toHaveURL(/\/sign-in\?state=expired$/);
  await expect(admin.status).toContainText('Your session ended');
  await expect(page.getByRole('navigation')).toHaveCount(0);
  await expect(admin.text('priya@example.org')).toHaveCount(0);
});

for (const width of [390, 1280]) {
  test(
    'navigates, remembers dark mode and signs out at ' + width + 'px',
    async ({ api, admin, page }) => {
      await admin.fit(width);
      await admin.open('/');
      await expect(admin.title).toHaveText('Events');
      await expect(admin.link('Events')).toHaveAttribute('aria-current', 'page');
      const account = page.getByRole('button', { name: /Account/ });
      if (width < 768) await account.click();
      await admin.radio('Dark').check();
      await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
      await page.reload();
      await expect(admin.text('Seashore safari')).toBeVisible();
      await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
      await admin.checkAccessibility();
      for (const label of ['Home page', 'Admins', 'Events']) {
        await admin.link(label).click();
        await expect(admin.title).toHaveText(label);
        await expect(admin.link(label)).toHaveAttribute('aria-current', 'page');
      }
      await account.click();
      await expect(admin.text('priya@example.org').filter({ visible: true }).last()).toBeVisible();
      await api.failNext('sign-out');
      await admin.button('Sign out').click();
      await expect(admin.alert).toContainText('Couldn’t sign out');
      await admin.button('Sign out').click();
      await expect(page).toHaveURL(/\/sign-in\?state=signed-out$/);
      await expect(admin.status).toContainText('You’re signed out');
      await admin.open('/admins');
      await expect(admin.title).toHaveText('Sign in to manage Oggio');
    },
  );
}
