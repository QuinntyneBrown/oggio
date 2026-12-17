// Acceptance Test
// Traces to: L2-192, L2-290
// Description: The link in an email opens a page that names the address, stops that one kind only when asked, and explains an expired link. A link in a share email stops one sender or all of them, without showing the address.
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/app';
import { accessibilityIssues } from '../pages/screen';

async function link(page: Page, kind: 'morning' | 'sunday', valid = true) {
  const stopped: string[] = [];
  await page.route('**/api/unsubscribe?*', (route) =>
    valid
      ? route.fulfill({ json: { kind, email: 'maya.rossi@example.test' } })
      : route.fulfill({ status: 404, json: {} }),
  );
  await page.route('**/unsubscribe?*', (route) => {
    if (route.request().method() !== 'POST') return route.fallback();
    stopped.push(new URL(route.request().url()).searchParams.get('t')!);
    return route.fulfill({ status: 200 });
  });
  return stopped;
}

for (const [kind, question, words, done] of [
  [
    'morning',
    'Stop the morning email?',
    'We’ll stop sending today’s pick to maya.rossi@example.test. You can turn it back on any time in My Account.',
    'No more morning emails to maya.rossi@example.test. You can turn them back on any time in My Account.',
  ],
  [
    'sunday',
    'Stop the Sunday look-ahead?',
    'We’ll stop sending the week’s best bets to maya.rossi@example.test. You can turn it back on any time in My Account.',
    'No more Sunday look-aheads to maya.rossi@example.test. You can turn them back on any time in My Account.',
  ],
] as const) {
  test(`the ${kind} link asks first and stops only when told`, async ({ page }) => {
    const stopped = await link(page, kind);
    await page.goto('/unsubscribe?t=signed');
    const title = page.getByRole('heading', { level: 1 });
    await expect(title).toHaveText(question);
    await expect(page.getByRole('main').getByText(words)).toBeVisible();
    await expect(page.getByRole('link', { name: 'Keep them' })).toBeVisible();
    await expect(page).toHaveTitle('Stop emails · Oggio');
    expect(stopped).toEqual([]);
    expect(await accessibilityIssues(page)).toEqual([]);
    await page.getByRole('button', { name: 'Stop emails' }).click();
    await expect(title).toHaveText('You’re unsubscribed');
    await expect(title).toBeFocused();
    await expect(page.getByRole('main').getByText(done)).toBeVisible();
    await expect(page.getByRole('link', { name: 'Open My Account' })).toHaveAttribute(
      'href',
      '/account',
    );
    expect(stopped).toEqual(['signed']);
  });
}

for (const [details, question, words, done] of [
  [
    { kind: 'share', name: 'Maya' },
    'Stop emails from Maya?',
    'Maya won’t be able to share events with you by email. Other families still can.',
    'Maya can’t share events with this address.',
  ],
  [
    { kind: 'share-all' },
    'Stop all Oggio emails?',
    'Nobody will be able to share events with you by email, and collection updates stop. If you have an Oggio account, your morning email and Sunday look-ahead stay as they are in My Account.',
    'Nobody can share events with this address, and collection updates to it have stopped. If you have an Oggio account, your morning email and Sunday look-ahead stay as they are in My Account.',
  ],
] as const) {
  test(`a ${details.kind} link asks first and needs no account`, async ({ page }) => {
    const stopped = await link(page, 'morning');
    await page.route('**/api/unsubscribe?*', (route) => route.fulfill({ json: details }));
    await page.goto('/unsubscribe?t=signed');
    const title = page.getByRole('heading', { level: 1 });
    await expect(title).toHaveText(question);
    await expect(page.getByRole('main').getByText(words)).toBeVisible();
    await expect(page.getByRole('link', { name: 'Keep them' })).toHaveAttribute('href', '/');
    await expect(page).toHaveTitle('Stop emails · Oggio');
    expect(stopped).toEqual([]);
    expect(await accessibilityIssues(page)).toEqual([]);
    await page.getByRole('button', { name: 'Stop emails' }).click();
    await expect(title).toHaveText('You won’t get these any more');
    await expect(title).toBeFocused();
    await expect(page.getByRole('main').getByText(done)).toBeVisible();
    await expect(page.getByRole('link', { name: 'Open Oggio' })).toHaveAttribute('href', '/');
    await expect(page.getByRole('link', { name: 'Open My Account' })).toHaveCount(0);
    expect(stopped).toEqual(['signed']);
    expect(await accessibilityIssues(page)).toEqual([]);
  });
}

test('an expired link says to sign in and nothing about an account', async ({ page }) => {
  const stopped = await link(page, 'morning', false);
  await page.goto('/unsubscribe?t=old');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('This link has expired');
  await expect(
    page.getByRole('main').getByText('Sign in to change your emails in My Account.'),
  ).toBeVisible();
  await expect(page.getByRole('link', { name: 'Sign in' })).toHaveAttribute(
    'href',
    '/sign-in?return=%2Faccount',
  );
  await expect(page.getByRole('main')).not.toContainText('@');
  expect(stopped).toEqual([]);
  expect(await accessibilityIssues(page)).toEqual([]);
});

test('a stop that fails says so and can be tried again', async ({ page }) => {
  await link(page, 'morning');
  let fail = true;
  await page.route('**/unsubscribe?*', (route) => {
    if (route.request().method() !== 'POST') return route.fallback();
    return route.fulfill({ status: fail ? 500 : 200 });
  });
  await page.goto('/unsubscribe?t=signed');
  const stop = page.getByRole('button', { name: 'Stop emails' });
  await stop.click();
  await expect(page.getByRole('alert')).toContainText(
    'Couldn’t stop the emails. Please try again.',
  );
  fail = false;
  await stop.click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('You’re unsubscribed');
});
