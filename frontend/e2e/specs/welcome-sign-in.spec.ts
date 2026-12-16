// Acceptance Test
// Traces to: L2-159, L2-152, L2-163, L2-174
// Description: Welcome offers Sign in on a first visit, beside Find events from 576 px and under it on a phone, never while resuming. A signed-in family skips Welcome and the sign-in pages.
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/app';
import { resumeSetup } from '../fixtures/household';

test('a first visit offers a quiet Sign in beside Find events and returns to Welcome', async ({
  welcome,
  page,
}) => {
  const account: string[] = [];
  page.on('request', (request) => {
    if (request.url().includes('/api/account')) account.push(request.url());
  });
  await page.setViewportSize({ width: 600, height: 900 });
  await welcome.open();
  const signIn = welcome.header.getByRole('button', { name: 'Sign in', exact: true });
  await expect(signIn).toBeVisible();
  await expect(welcome.header.getByRole('button')).toHaveText(['Sign in', 'Find events']);
  // The footer copy is for phones only, and Welcome never offers Sign up.
  await expect(welcome.button('I have an account · Sign in')).toBeHidden();
  await expect(page.getByRole('button', { name: /Sign up/ })).toHaveCount(0);
  expect(await welcome.accessibilityIssues()).toEqual([]);
  await signIn.press('Enter');
  await expect(page).toHaveURL('/sign-in?return=%2F');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Welcome back');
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
  await page.setViewportSize({ width: 390, height: 844 });
  await welcome.open();
  const signIn = welcome.footer.getByRole('button', { name: 'I have an account · Sign in' });
  await expect(signIn).toBeVisible();
  await expect(welcome.footer.getByRole('button')).toHaveText([
    'Find events',
    'I have an account · Sign in',
  ]);
  await expect(welcome.header.getByRole('button', { name: 'Sign in', exact: true })).toBeHidden();
  const box = (await signIn.boundingBox())!;
  expect(Math.round(box.width)).toBe(390 - 2 * 20);
  expect(box.height).toBeGreaterThanOrEqual(44);
  expect(await welcome.accessibilityIssues()).toEqual([]);
  await signIn.click();
  await expect(page).toHaveURL('/sign-in?return=%2F');
});

test('Sign in is not offered while a household is being resumed', async ({ welcome, page }) => {
  for (const width of [390, 800]) {
    await page.setViewportSize({ width, height: 844 });
    await resumeSetup(page, 'faith');
    await welcome.open();
    await expect(welcome.heading('Welcome back, Maya.')).toBeVisible();
    await expect(page.getByRole('button', { name: /Sign in/ })).toHaveCount(0);
    await expect(welcome.button('Start over').first()).toBeAttached();
  }
});

/** A browser the server has signed in: the hint it sets with the session, and who it belongs to. */
async function signedIn(page: Page) {
  // The hint holds no secret. It only says that asking who is signed in is worthwhile.
  await page.addInitScript(() => {
    document.cookie = '__Host-oggio-account=1; Path=/; Secure; SameSite=Lax';
  });
  await page.route('**/api/account', (route) =>
    route.fulfill({
      json: {
        name: 'Maya Rossi',
        email: 'maya.rossi@gmail.com',
        pictureUrl: null,
        createdAt: '2026-06-02T12:00:00Z',
      },
    }),
  );
}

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
