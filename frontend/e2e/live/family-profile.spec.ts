// Acceptance Test
// Traces to: L2-170, L2-175, L2-176, L2-181
// Description: Follow an account link through sign-in and restore a page after server-side revocation.
import { expect, test } from '../fixtures/pages';
import { answerGoogle, familyHost, signInFamily } from '../fixtures/family-sign-in';
import { AccountPage } from '../pages/account';
import { SignInPage } from '../pages/sign-in';

// Keep this family separate from the other sign-in tests on the same test clock.
const family = { baseURL: familyHost, extraHTTPHeaders: { 'X-Forwarded-For': '192.0.2.70' } };
test.use(family);

test('a signed-out account link works before setup and a restored page forgets a revoked profile', async ({
  page,
  browser,
  playwright,
}) => {
  await signInFamily(page, 'river', 'sign-up');
  await expect(page).toHaveURL('/setup/about');
  const other = await browser.newContext(family);
  try {
    const tab = await other.newPage();
    const account = new AccountPage(tab);
    const screen = new SignInPage(tab);
    const trips = await answerGoogle(tab, 'river');
    const reads: number[] = [];
    tab.on('response', (response) => {
      if (response.url() === familyHost + '/api/account') reads.push(response.status());
    });
    const redirect = '/sign-in?return=%2Faccount';
    await tab.goto('/account/deep');
    await expect(tab).toHaveURL(redirect);
    await expect(screen.google).toBeEnabled();
    expect(reads).toEqual([]);
    const profile = tab.waitForResponse('**/api/account');
    await screen.google.click();
    await expect(tab).toHaveURL('/account');
    await expect(account.title).toHaveText('Family river');
    await expect(account.title).toBeFocused();
    await expect(account.email).toHaveText('river@example.org');
    const response = await profile;
    expect(response.headers()['cache-control']).toBe('no-store');
    expect(response.headers()['vary'].toLowerCase()).toContain('cookie');
    expect(await response.json()).toEqual({
      name: 'Family river',
      email: 'river@example.org',
      pictureUrl: 'https://lh3.googleusercontent.com/a/photo=s96-c',
      createdAt: expect.any(String),
    });
    await expect(tab).toHaveTitle('My account · Oggio');
    await expect(account.avatar.locator('img')).toBeVisible();

    // Revoke on the server without clearing the restored tab's hint or session cookie.
    await account.cached('pagehide');
    await expect(account.main).not.toContainText('river');
    const remote = await playwright.request.newContext({
      ...family,
      storageState: await other.storageState(),
    });
    try {
      const ended = await remote.post('/api/auth/sign-out', { headers: { Origin: familyHost } });
      expect(ended.status()).toBe(204);
    } finally {
      await remote.dispose();
    }
    await account.cached('pageshow');
    await expect(tab).toHaveURL(redirect);
    await expect(screen.google).toBeEnabled();
    await expect(account.main).not.toContainText('river');
    expect(reads).toEqual([200, 401]);
    expect(trips()).toBe(1);
    expect((await other.request.get('/api/household')).status()).toBe(200);
    expect((await page.request.get('/api/account')).status()).toBe(200);
  } finally {
    await other.close();
  }
});

test('signing out in another window clears an open account without waiting for navigation', async ({
  page,
  account,
  context,
}) => {
  await signInFamily(page, 'brook', 'sign-up', '/account');
  await expect(account.email).toHaveText('brook@example.org');
  const sibling = await context.newPage();
  const other = new AccountPage(sibling);
  const trips = await answerGoogle(sibling, 'brook');
  await other.open();
  await expect(other.title).toHaveText('Family brook');
  await other.signOut.click();
  await expect(sibling).toHaveURL('/');
  await expect(page).toHaveURL('/sign-in?return=%2Faccount');
  await expect(account.main).not.toContainText('brook');
  await expect(account.avatar).toHaveCount(0);
  expect(trips()).toBe(0);
  expect((await context.request.get('/api/account')).status()).toBe(401);
  expect((await context.request.get('/api/household')).status()).toBe(200);
});

test('a second Google return replaces the account in every visible window', async ({
  page,
  account,
  context,
}) => {
  // Both windows open the sign-up page while signed out. The second can finish after the first.
  const sibling = await context.newPage();
  const form = new SignInPage(sibling);
  const trips = await answerGoogle(sibling, 'forest');
  await form.open('sign-up', '?return=%2Faccount');
  await expect(form.google).toBeEnabled();
  await signInFamily(page, 'meadow', 'sign-up', '/account');
  await expect(account.email).toHaveText('meadow@example.org');
  await form.google.click();
  await expect(new AccountPage(sibling).email).toHaveText('forest@example.org');
  await expect(account.email).toHaveText('forest@example.org');
  await expect(account.main).not.toContainText('meadow');
  expect(trips()).toBe(1);
});
