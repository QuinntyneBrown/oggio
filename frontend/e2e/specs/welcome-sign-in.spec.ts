// Acceptance Test
// Traces to: L2-159, L2-152, L2-163, L2-165, L2-174
// Description: Welcome offers Sign in on a first visit, beside Find events from 576 px and under it on a phone, never while resuming. A signed-in family skips Welcome and the sign-in pages.
import { signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { resumeSetup } from '../fixtures/household';
import { SignInPage } from '../pages/sign-in';

test('Find events starts anonymous setup without an account request or a call to Google', async ({
  page,
  baseURL,
  welcome,
  setup,
}) => {
  const unexpected: string[] = [];
  page.on('request', (request) => {
    const { origin, pathname } = new URL(request.url());
    if (origin !== baseURL || /^\/api\/(account|auth)\b/.test(pathname))
      unexpected.push(origin + pathname);
  });
  await welcome.open();
  await welcome.start();
  await expect(page).toHaveURL('/setup/about');
  await expect(setup.title).toBeVisible();
  expect(unexpected).toEqual([]);
  const cookies = await page.context().cookies();
  expect(
    cookies.filter((cookie) => /^__Host-oggio-(account|auth|session)$/.test(cookie.name)),
  ).toEqual([]);
});

for (const exit of ['home', 'back'] as const) {
  test(`${exit} skips mode changes and returns to the original Welcome visit`, async ({
    welcome,
    page,
  }) => {
    const screen = new SignInPage(page);
    const writes: string[] = [];
    page.on('request', (request) => {
      if (request.method() !== 'GET') writes.push(request.method() + ' ' + request.url());
    });
    await welcome.open('/?visit=family');
    await welcome.button('I have an account · Sign in').press('Enter');
    await screen.link('Sign up').press('Enter');
    await expect(page).toHaveURL('/sign-up?return=%2F');
    await screen[exit].press('Enter');
    await expect(page).toHaveURL('/?visit=family');
    await expect(welcome.headline).toBeVisible();
    expect(writes).toEqual([]);
  });
}

test('direct sign-in falls back to Welcome after switching modes', async ({ welcome, page }) => {
  const screen = new SignInPage(page);
  await screen.open('sign-in', '?state=error&return=%2Fplans');
  await expect(screen.alert).toBeVisible();
  await screen.link('Sign up').press('Enter');
  await expect(page).toHaveURL('/sign-up?return=%2Fplans');
  await expect(screen.alert).toHaveCount(0);
  await screen.back.press('Enter');
  await expect(page).toHaveURL('/');
  await expect(welcome.headline).toBeVisible();
});

test('the sign-up aside uses the same published pick and photo as Welcome', async ({
  welcome,
  page,
}) => {
  const screen = new SignInPage(page);
  const pick = {
    title: 'Winter concert',
    date: '2026-12-19',
    when: '10:00 AM – 11:00 AM',
    location: 'River Hall, Ottawa',
    cost: 'Free',
    image: '/api/home-pick/photo/test',
    alt: 'A choir on stage',
  };
  await page.route('**/api/home-pick', (route) => route.fulfill({ json: pick }));
  await page.route('**/api/home-pick/photo/test*', (route) =>
    route.fulfill({ path: '../docs/mocks/assets/admin/p1.jpg' }),
  );
  await page.setViewportSize({ width: 991, height: 800 });
  await welcome.open();
  await expect(welcome.featured).toContainText(pick.title);
  await expect(welcome.photo).toHaveAttribute('src', pick.image);
  await welcome.header.getByRole('button', { name: 'Sign in' }).click();
  await screen.link('Sign up').click();
  await expect(screen.google).toHaveAccessibleName('Sign up with Google');
  await expect(screen.aside).toHaveCount(0);
  await page.setViewportSize({ width: 992, height: 800 });
  await expect(screen.aside).toBeVisible();
  await expect(screen.aside).toContainText('Today’s pick near Ottawa');
  await expect(screen.aside).toContainText(pick.title);
  await expect(screen.aside).toContainText(pick.when + ' · River Hall · Free');
  await expect(screen.aside.locator('img')).toHaveAttribute('src', pick.image);
  await expect(screen.aside).toHaveAttribute('aria-hidden', 'true');
  await expect(screen.aside.locator('a')).toHaveCount(0);
});

test('a first visit offers a quiet Sign in beside Find events and returns to Welcome', async ({
  welcome,
  page,
}) => {
  const account: string[] = [];
  page.on('request', (request) => {
    if (request.url().includes('/api/account')) account.push(request.url());
  });
  await page.setViewportSize({ width: 576, height: 900 });
  await welcome.open();
  const signIn = welcome.header.getByRole('button', { name: 'Sign in', exact: true });
  await expect(signIn).toBeVisible();
  await expect(signIn).toHaveClass(/btn--ghost/);
  await expect(welcome.header.getByRole('button')).toHaveText(['Sign in', 'Find events']);
  // The footer copy is for phones only, and Welcome never offers Sign up.
  await expect(welcome.button('I have an account · Sign in')).toBeHidden();
  await expect(page.getByRole('button', { name: /Sign up/ })).toHaveCount(0);
  expect(await welcome.accessibilityIssues()).toEqual([]);
  await signIn.press('Enter');
  await expect(page).toHaveURL('/sign-in?return=%2F');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Welcome back');
  await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
  // Back returns to the page the visitor came from, and nothing was created.
  await page.getByRole('button', { name: 'Back' }).click();
  await expect(page).toHaveURL('/');
  await expect(welcome.headline).toHaveCount(1);
  // L2-180: a household with no account never asks who is signed in.
  expect(account).toEqual([]);
});

test('a phone offers "I have an account · Sign in" under Find events', async ({
  welcome,
  page,
}) => {
  await page.setViewportSize({ width: 575, height: 844 });
  await welcome.open();
  const signIn = welcome.footer.getByRole('button', { name: 'I have an account · Sign in' });
  await expect(signIn).toBeVisible();
  await expect(signIn).toHaveClass(/btn--ghost/);
  await expect(welcome.footer.getByRole('button')).toHaveText([
    'Find events',
    'I have an account · Sign in',
  ]);
  await expect(welcome.header.getByRole('button', { name: 'Sign in', exact: true })).toBeHidden();
  const box = (await signIn.boundingBox())!;
  await expect(welcome.footer).toHaveCSS('position', 'sticky');
  expect(Math.round(box.width)).toBe(575 - 2 * 20);
  await expect(page.getByRole('button', { name: /Sign up/ })).toHaveCount(0);
  expect(box.height).toBeGreaterThanOrEqual(44);
  expect(await welcome.accessibilityIssues()).toEqual([]);
  await signIn.click();
  await expect(page).toHaveURL('/sign-in?return=%2F');
});

test('Sign in is not offered while a household is being resumed', async ({ welcome, page }) => {
  for (const width of [390, 575, 576, 800]) {
    await page.setViewportSize({ width, height: 844 });
    await resumeSetup(page, 'faith');
    await welcome.open();
    await expect(welcome.heading('Welcome back, Maya.')).toBeVisible();
    await expect(page.getByRole('button', { name: /Sign in/ })).toHaveCount(0);
    const actions = width < 576 ? welcome.footer : welcome.header;
    await expect(actions.getByRole('button', { name: 'Start over' })).toBeVisible();
  }
});

test('a signed-in family skips Welcome and the sign-in pages for its question', async ({
  welcome,
  page,
}) => {
  await signedIn(page);
  await resumeSetup(page, 'faith');
  await welcome.open();
  await expect(page).toHaveURL('/setup/faith');
  for (const path of ['/sign-in', '/sign-up?return=%2Fplans']) {
    await page.goto(path);
    await expect(page).toHaveURL('/setup/faith');
  }
});

test.describe('with setup finished', () => {
  test.use({ complete: true });

  test('a signed-in family skips Welcome and the sign-in pages for Today', async ({
    today,
    page,
  }) => {
    await signedIn(page);
    for (const path of ['/', '/sign-in', '/sign-up?return=%2Fplans']) {
      await page.goto(path);
      await expect(page).toHaveURL('/today');
      await expect(today.nav.tab('Today')).toHaveAttribute('aria-current', 'page');
    }
  });
});
