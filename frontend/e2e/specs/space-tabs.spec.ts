// Acceptance Test
// Traces to: L2-041, L2-043, L2-083, L2-084, L2-085
// Description: App tabs use the width of phone, tablet and desktop screens.
import { expect } from '@playwright/test';
import { test } from '../fixtures/app';
import { expectNoSidewaysScroll, expectSpaceRules, sizes } from '../fixtures/space';

test.use({ complete: true });

for (const [width, height] of sizes) {
  test(`Ahead at ${width}×${height}`, async ({ home, page }) => {
    await page.setViewportSize({ width, height });
    await page.goto('/ahead');
    await expect(home.days).toHaveCount(7);
    const key = page.getByRole('complementary', { name: 'How sure are we?' });
    if (width >= 1200) {
      // The confidence key sits beside the week in the side region (L2-043, L2-084).
      await expect(key).toBeVisible();
      const [list, side] = [
        await page.locator('.week__main').boundingBox(),
        await key.boundingBox(),
      ];
      expect(side!.x).toBeGreaterThan(list!.x + list!.width);
      await expect(key.getByRole('term')).toHaveText(['Verified', 'Likely', 'Early look']);
    } else {
      await expect(key).toBeHidden();
    }
    await expectSpaceRules(page, {
      content: page.locator('main.forecast'),
      action: page.getByRole('tab', { name: 'Next 30 days' }),
      shell: width >= 768 ? page.locator('.app__side') : undefined,
    });
    if (width === 390) await expectNoSidewaysScroll(page);
  });
}
