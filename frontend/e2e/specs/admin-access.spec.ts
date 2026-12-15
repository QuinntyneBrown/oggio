// Acceptance Test
// Traces to: L2-113, L2-114, L2-119
// Description: Sign in, navigate, change the theme and end an admin session.
import { expect, test } from '../fixtures/admin';

test('guards deep links, shows the public pick and waits for Google before loading events', async ({
  admin,
  page,
}) => {
  admin.api.session.me = null;
  await admin.open('/events/seashore/images');
  await expect(page).toHaveURL(/:4783\/sign-in$/);
  await expect(admin.title).toHaveText('Sign in to manage Oggio');
  await expect(admin.button('Continue with Google')).toBeEnabled();
  expect(admin.api.requests).not.toContain('GET /api/admin/events');
  await admin.fit(360);
  await admin.checkAccessibility();
  await admin.fit(1280);
  await expect(admin.heading('Seashore safari')).toBeVisible();
  await expect(page.getByRole('img', { name: 'Family at the rock pools' })).toBeVisible();
  await admin.checkAccessibility();
  // The 204 keeps the original document visible while Google has not returned an account.
  await page.route('**/api/admin/google', (route) => route.fulfill({ status: 204 }), { times: 1 });
  await admin.button('Continue with Google').press('Enter');
  await expect(admin.button('Waiting for Google…')).toBeDisabled();
  await page.reload();
  await admin.button('Continue with Google').click();
  await expect(admin.title).toHaveText('Events');
  await expect(admin.text('Seashore safari')).toBeVisible();
});

test('explains denied and failed sign-in, disabled Google access and retry on session failure', async ({
  admin,
  page,
}) => {
  Object.assign(admin.api.session, { me: null, deniedEmail: 'guest@example.org' });
  await admin.open('/sign-in?state=denied');
  await expect(admin.title).toHaveText('This account isn’t an admin');
  await expect(admin.text('guest@example.org')).toBeVisible();
  await expect(admin.button('Use another Google account')).toBeEnabled();
  await admin.checkAccessibility();
  await admin.open('/sign-in?state=error');
  await expect(admin.alert).toContainText('Google sign-in didn’t finish');
  admin.api.session.configured = false;
  await admin.open('/sign-in');
  await expect(admin.button('Continue with Google')).toBeDisabled();
  await expect(page.getByText(/hasn’t been set up/)).toBeVisible();
  admin.api.session.configured = true;
  await admin.failNext('session');
  await admin.open('/sign-in');
  await expect(admin.alert).toContainText('Couldn’t check your account');
  await admin.button('Try again').click();
  await expect(admin.button('Continue with Google')).toBeEnabled();
});

test('expires a session during an authenticated request and removes the private view', async ({
  admin,
  page,
}) => {
  await admin.open('/events');
  await expect(admin.text('Seashore safari')).toBeVisible();
  admin.api.session.me = null;
  await admin.link('Admins').click();
  await expect(page).toHaveURL(/\/sign-in\?state=expired$/);
  await expect(admin.status).toContainText('Your session ended');
  await expect(page.getByRole('navigation')).toHaveCount(0);
  await expect(admin.text('priya@example.org')).toHaveCount(0);
});

for (const width of [390, 1280]) {
  test(
    'navigates, remembers dark mode and signs out at ' + width + 'px',
    async ({ admin, page }) => {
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
      await admin.failNext('sign-out');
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
