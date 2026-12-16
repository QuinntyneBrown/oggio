// Acceptance Test
// Traces to: L2-159, L2-160, L2-171, L2-172, L2-175, L2-177
// Description: Sign out from a failed profile, clear private browser state and retain the household and other sessions.
import { expect, test } from '../fixtures/pages';
import { familyHost, signInFamily } from '../fixtures/family-sign-in';
import { SignInPage } from '../pages/sign-in';

const family = { baseURL: familyHost, extraHTTPHeaders: { 'X-Forwarded-For': '192.0.2.71' } };
test.use(family);

test('a failed profile read cannot trap a family or leave its account on a shared computer', async ({
  page,
  context,
  setup,
  account,
  welcome,
  browser,
  playwright,
}) => {
  await signInFamily(page, 'maple', 'sign-up');
  await expect(page).toHaveURL('/setup/about');
  await setup.firstName.fill('Jules');
  await setup.chooseRadio('Just me');
  await expect(page).toHaveURL('/setup/faith');
  const household = await (await page.request.get('/api/household')).json();
  const cookies = await context.cookies();
  const home = cookies.find((cookie) => cookie.name === '__Host-oggio');
  expect(home).toBeDefined();
  const other = await browser.newContext(family);
  const copy = await playwright.request.newContext({
    ...family,
    storageState: await context.storageState(),
  });
  try {
    const second = await other.newPage();
    await signInFamily(second, 'maple', 'sign-in', '/account');
    await expect(second).toHaveURL('/account');
    expect((await copy.get('/api/account')).status()).toBe(200);

    // Only the profile read fails. Sign-in, revocation and household persistence use the live server.
    await page.route('**/api/account', (route) => route.abort('internetdisconnected'));
    await account.open();
    await expect(account.alert).toContainText('Couldn’t load your account.');
    await expect(account.signOut).toBeEnabled();
    await page.evaluate(async () => {
      const cache = await caches.open('mixed-responses');
      for (const path of ['/api/account', '/api/account/preferences', '/api/auth/state']) {
        await cache.put(path, new Response('maple@example.org'));
      }
      await cache.put('/api/household', new Response('household'));
      sessionStorage.setItem('oggio.account.profile', 'maple@example.org');
      sessionStorage.setItem('draft.account.notifications', 'private draft');
      sessionStorage.setItem('draft.plan', 'household draft');
    });
    const ending = page.waitForResponse('**/api/auth/sign-out');
    await account.signOut.press('Enter');
    const ended = await ending;
    expect(ended.request().method()).toBe('POST');
    expect(ended.request().postData()).toBeNull();
    expect(ended.status()).toBe(204);
    expect(ended.headers()['cache-control']).toBe('no-store');
    await expect(page).toHaveURL('/');
    await expect(welcome.signedOut).toHaveCount(1);
    await expect(account.accountEntry).toHaveCount(0);
    const remaining = await page.evaluate(async () => {
      const cache = await caches.open('mixed-responses');
      return {
        cached: (await cache.keys()).map((request) => new URL(request.url).pathname),
        profile: sessionStorage.getItem('oggio.account.profile'),
        draft: sessionStorage.getItem('draft.account.notifications'),
        plan: sessionStorage.getItem('draft.plan'),
      };
    });
    expect(remaining).toEqual({
      cached: ['/api/household'],
      profile: null,
      draft: null,
      plan: 'household draft',
    });
    const after = await context.cookies();
    expect(after.find((cookie) => cookie.name === home!.name)?.value).toBe(home!.value);
    for (const name of ['__Host-oggio-session', '__Host-oggio-account'])
      expect(after.some((cookie) => cookie.name === name)).toBe(false);
    expect((await copy.get('/api/account')).status()).toBe(401);
    expect((await other.request.get('/api/account')).status()).toBe(200);
    expect(await (await page.request.get('/api/household')).json()).toEqual(household);

    await page.goBack();
    await expect(page).toHaveURL('/sign-in?return=%2Faccount');
    await expect(new SignInPage(page).google).toBeEnabled();
    await expect(account.main).not.toContainText('maple');
    await welcome.open();
    await expect(welcome.carryOn).toBeVisible();
    await expect(welcome.signedOut).toHaveCount(0);
    await welcome.resume();
    await expect(page).toHaveURL('/setup/faith');
  } finally {
    await copy.dispose();
    await other.close();
  }
});
