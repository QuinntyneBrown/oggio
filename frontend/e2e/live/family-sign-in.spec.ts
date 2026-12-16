// Acceptance Test
// Traces to: L2-154, L2-155, L2-157, L2-162, L2-163, L2-168
// Description: Two isolated browsers share a real account and household through Google returns, grouped setup and SQLite.
import { expect, test } from '../fixtures/pages';
import { familyHost, signInFamily } from '../fixtures/family-sign-in';
import { SetupPage } from '../pages/setup';
import { SignInPage } from '../pages/sign-in';

test.use({ baseURL: familyHost });

test('a wide sign-in loads one sized version of the bundled photo', async ({ page }) => {
  const screen = new SignInPage(page);
  await page.setViewportSize({ width: 1700, height: 900 });
  const photos: string[] = [];
  page.on('request', (request) => {
    if (request.resourceType() === 'image') photos.push(new URL(request.url()).pathname);
  });
  const response = page.waitForResponse('**/api/home-pick/photo/original?width=688&height=800');
  await screen.open();
  const preview = await response;
  expect(preview.headers()['content-type']).toBe('image/webp');
  expect((await preview.body()).length).toBeGreaterThan(0);
  const image = screen.aside.locator('img');
  await image.evaluate((img: HTMLImageElement) => img.decode());
  expect((await image.boundingBox())?.width).toBe(688);
  expect(photos).toEqual(['/api/home-pick/photo/original']);
});

test('the second browser resumes setup before its return and stores no readable session secret', async ({
  page,
  setup,
  browser,
}) => {
  await signInFamily(page, 'robin', 'sign-up');
  await expect(page).toHaveURL('/setup/about');
  await setup.firstName.fill('Morgan');
  await setup.chooseRadio('Just me');
  await expect(page).toHaveURL('/setup/faith');

  const other = await browser.newContext({ baseURL: familyHost });
  try {
    const second = await other.newPage();
    const form = new SetupPage(second);
    const logs: string[] = [];
    second.on('console', (entry) => logs.push(entry.text()));
    await signInFamily(second, 'robin', 'sign-in', '/plans');
    await expect(second).toHaveURL('/setup/faith?return=%2Fplans');
    const cookies = await other.cookies();
    const session = cookies.find((c) => c.name === '__Host-oggio-session')!;
    const household = cookies.find((c) => c.name === '__Host-oggio')!;
    for (const cookie of [session, household])
      expect(cookie).toMatchObject({ secure: true, httpOnly: true, sameSite: 'Lax', path: '/' });
    const first = await page.context().cookies();
    expect(first.find((c) => c.name === session.name)?.value).not.toBe(session.value);
    await second.reload();
    await form.previous.click();
    await expect(form.firstName).toHaveValue('Morgan');
    await form.next();
    await form.skipQuestion();
    await form.enter('Ottawa');
    await expect(second).toHaveURL('/setup/driving?return=%2Fplans');
    await form.next();
    await form.noPlans.click();
    await expect(second).toHaveURL('/plans');
    const exposed = await second.evaluate(() =>
      [
        location.href,
        document.documentElement.outerHTML,
        document.cookie,
        JSON.stringify(localStorage),
        JSON.stringify(sessionStorage),
      ].join(' '),
    );
    for (const secret of [
      session.value,
      household.value,
      'fixture-subject-robin',
      'access-token-oggio-must-drop',
      'code=',
      'id_token',
    ])
      expect(exposed + logs.join(' ')).not.toContain(secret);
    const saved = await page.request.get('/api/household');
    expect((await saved.json()).next).toBeNull();
  } finally {
    await other.close();
  }
});

test('an unknown sign-in waits for a choice and completes it without another provider trip', async ({
  page,
}) => {
  const screen = new SignInPage(page);
  const trips = await signInFamily(page, 'juniper', 'sign-in', '/ahead');
  await expect(screen.accept).toHaveText('Sign up with juniper@example.org');
  expect((await page.request.get('/api/account')).status()).toBe(401);
  await screen.accept.click();
  await expect(page).toHaveURL('/setup/about?return=%2Fahead');
  expect((await page.request.get('/api/account')).status()).toBe(200);
  expect(trips()).toBe(1);
});

for (const action of ['accept', 'discard', 'replace'] as const) {
  test(`a stale tab cannot ${action} another tab's sign-up choice`, async ({ page, context }) => {
    const old = new SignInPage(page);
    const earlierTrips = await signInFamily(page, 'early' + action);
    await expect(old.accept).toHaveText('Sign up with early' + action + '@example.org');

    const second = await context.newPage();
    const current = new SignInPage(second);
    const trips = await signInFamily(second, 'late' + action);
    const email = 'late' + action + '@example.org';
    await expect(current.accept).toHaveText('Sign up with ' + email);
    const path = action === 'replace' ? 'google/start' : 'pending/' + action;
    const response = context.waitForEvent('response', (r) => r.url().endsWith('/api/auth/' + path));
    if (action === 'accept') await old.accept.click();
    else if (action === 'replace') await old.google.click();
    else await old.back.click();
    expect((await response).status()).toBe(action === 'discard' ? 204 : 410);
    expect(earlierTrips()).toBe(1);
    expect((await second.request.get('/api/account')).status()).toBe(401);
    const pending = await second.request.get('/api/auth/state');
    expect((await pending.json()).pendingEmail).toBe(email);
    await expect(current.accept).toHaveText('Sign up with ' + email);
    await current.accept.click();
    await expect(second).toHaveURL('/setup/about');
    expect((await (await second.request.get('/api/account')).json()).email).toBe(email);
    expect(trips()).toBe(1);
  });
}
