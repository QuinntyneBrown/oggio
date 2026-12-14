// Acceptance Test
// Traces to: L2-001, L2-082, L2-083, L2-084, L2-085
// Description: New visitors land on Welcome, which fills phone, tablet and desktop screens.
import { expect } from '@playwright/test';
import { test } from '../fixtures/app';
import { expectNoSidewaysScroll, expectSpaceRules, sizes } from '../fixtures/space';

/** L2-084 criterion 3: 64 px from XL, 52 px at LG and 40 px below. */
const heading = (width: number) => (width >= 1200 ? 64 : width >= 992 ? 52 : 40);

for (const [width, height] of sizes) {
  test(`Welcome at ${width}×${height}`, async ({ home, page }) => {
    await page.setViewportSize({ width, height });
    await home.open();
    const title = home.heading('One good thing to do today, picked for your family.');
    await expect(title).toBeVisible();
    await expect(page).toHaveURL(/\/$/);
    expect(await title.evaluate((el) => getComputedStyle(el).fontSize)).toBe(heading(width) + 'px');
    const side = page.locator('.welcome-side');
    if (width >= 768) {
      // L2-083 criterion 1: two columns, the illustration in a column of its own.
      const [copy, art] = [
        await page.locator('main.welcome').boundingBox(),
        await side.boundingBox(),
      ];
      expect(art!.x).toBeGreaterThanOrEqual(copy!.x + copy!.width - 1);
      expect(art!.width).toBeGreaterThanOrEqual(width * 0.4);
    } else {
      await expect(side).toBeHidden();
    }
    await expectSpaceRules(page, {
      content: page.locator(width >= 768 ? '.welcome-layout' : 'main.welcome'),
      action: home.button('Get started'),
    });
    if (width === 390) await expectNoSidewaysScroll(page);
  });
}

test.describe('a returning household', () => {
  test.use({ complete: true });
  test('goes from / to Today instead of Welcome', async ({ home, page }) => {
    await home.open();
    await expect(home.heading('One good thing today, Ada.')).toBeVisible();
    await expect(page.locator('main.welcome')).toHaveCount(0);
  });
});
