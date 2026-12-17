// Acceptance Test
// Traces to: L2-075, L2-192, L2-226
// Description: The wordmark stands alone while the first page opens. Every page after it shows one wordmark at most, and Privacy belongs to setup.
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/app';
import { resumeSetup } from '../fixtures/household';
import { WelcomePage } from '../pages/welcome';

const wordmark = (page: Page) => page.getByRole('img', { name: 'Oggio', exact: true });

/** Hold each read of the household until the returned function is called. */
async function holdHousehold(page: Page) {
  let release!: () => void;
  const answered = new Promise<void>((resolve) => (release = resolve));
  // Every read, because one from before the reload can still be on its way.
  await page.route('**/api/household', async (route) => {
    await answered;
    await route.fallback().catch(() => undefined);
  });
  return release;
}

async function expectOnlyWordmark(page: Page) {
  await expect(wordmark(page)).toHaveCount(1);
  await expect(wordmark(page)).toBeInViewport({ ratio: 1 });
  await expect(page.getByRole('button')).toHaveCount(0);
  await expect(page.getByRole('navigation')).toHaveCount(0);
}

for (const width of [390, 1280]) {
  test.describe(width + 'px', () => {
    test.use({ viewport: { width, height: 800 } });

    test('Welcome opens from the wordmark alone', async ({ api, page }) => {
      void api;
      const release = await holdHousehold(page);
      await page.goto('/');
      await expectOnlyWordmark(page);
      release();
      await expect(new WelcomePage(page).findEvents).toBeVisible();
      await expect(wordmark(page).filter({ visible: true })).toHaveCount(1);
    });

    test('setup opens from the wordmark alone', async ({ page, setup }) => {
      await resumeSetup(page, 'partner');
      const release = await holdHousehold(page);
      await page.reload();
      await expectOnlyWordmark(page);
      release();
      await expect(setup.current).toBeVisible();
      await expect(setup.privacy.privacy).toHaveCount(1);
      await expect(setup.wordmark.filter({ visible: true })).toHaveCount(width >= 992 ? 1 : 0);
    });

    test.describe('a finished household', () => {
      test.use({ complete: true });
      test('Today opens from the wordmark alone', async ({ page, today }) => {
        const release = await holdHousehold(page);
        await page.goto('/today');
        await expectOnlyWordmark(page);
        release();
        await expect(today.nav.tab('Today')).toBeVisible();
        await expect(page.getByRole('button', { name: 'Privacy', exact: true })).toHaveCount(0);
      });
    });

    test('an email link opens a page with one wordmark and no Privacy', async ({ page }) => {
      await page.route('**/api/unsubscribe?*', (route) =>
        route.fulfill({ json: { kind: 'morning', email: 'maya.rossi@example.test' } }),
      );
      await page.goto('/unsubscribe?t=signed');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText('Stop the morning email?');
      await expect(wordmark(page)).toHaveCount(1);
      await expect(page.getByRole('button', { name: 'Privacy', exact: true })).toHaveCount(0);
    });
  });
}
