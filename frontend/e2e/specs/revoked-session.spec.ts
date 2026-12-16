// Acceptance Test
// Traces to: L2-205
// Description: A browser signed out from elsewhere quietly loses the account and keeps working, with no message.
import type { Page } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { mockApi } from '../fixtures/mock-api';

test.beforeEach(async ({ page, baseURL }) => {
  await mockApi(page, baseURL!, { complete: true, empty: false });
});

// The browser logs each refusal, so the mock's error list is not asserted.
test.use({ mocked: false });

/** Signed in until `end` is called; after that every account call is refused. */
async function session(page: Page) {
  let ended = false;
  const refused = () => ({ status: 401, json: {} });
  await signedIn(page, maya, (route) => route.fulfill(ended ? refused() : { json: maya }));
  await page.route('**/api/account/*', (route) =>
    ended ? route.fulfill(refused()) : route.fallback(),
  );
  return () => void (ended = true);
}

const entry = (page: Page) => page.getByRole('link', { name: 'My account' });

for (const path of ['/today', '/ahead', '/plans', '/household']) {
  test(`${path} loses the account entry and says nothing`, async ({ page }) => {
    const end = await session(page);
    await page.goto(path);
    await expect(entry(page)).toBeVisible();
    const heading = await page.getByRole('heading', { level: 1 }).textContent();
    end();
    await page.reload();
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(heading!);
    await expect(entry(page)).toHaveCount(0);
    await expect(page).toHaveURL(new RegExp(path + '$'));
    await expect(page.getByRole('alert')).toHaveCount(0);
    await expect(page.getByText(/signed (you )?out/i)).toHaveCount(0);
  });
}

test('My Account goes to sign in once, and Back does not bring it back', async ({
  today,
  page,
}) => {
  void today;
  const end = await session(page);
  await page.goto('/today');
  await entry(page).click();
  await expect(page.getByRole('heading', { name: 'Signed in on' })).toBeVisible();
  end();
  const visits: string[] = [];
  page.on('framenavigated', (frame) => frame === page.mainFrame() && visits.push(frame.url()));
  await page.reload();
  await expect(page).toHaveURL(/\/sign-in\?return=%2Faccount$/);
  await page.waitForTimeout(300);
  expect(visits.filter((url) => url.includes('/sign-in'))).toHaveLength(1);
  await page.goBack();
  await expect(page.getByRole('heading', { name: 'Signed in on' })).toHaveCount(0);
});

// Criterion 4.
test('a browser that was offline when it was signed out learns it on its first call', async ({
  page,
}) => {
  let answer: 'ok' | 'offline' | 'refused' = 'ok';
  await signedIn(page, maya, (route) =>
    answer === 'offline'
      ? route.abort('internetdisconnected')
      : route.fulfill(answer === 'ok' ? { json: maya } : { status: 401, json: {} }),
  );
  await page.goto('/today');
  await expect(entry(page)).toBeVisible();
  answer = 'offline';
  await page.reload();
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  answer = 'refused';
  await page.reload();
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await expect(entry(page)).toHaveCount(0);
  await expect(page.getByRole('alert')).toHaveCount(0);
});
