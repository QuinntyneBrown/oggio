// Acceptance Test
// Traces to: L2-041, L2-086
// Description: Switch the forecast period and check accessibility once the new selection settles.
import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test.use({ complete: true });
test('switches between week and month', async ({ home, page }) => {
  await home.open();
  await home.link('Ahead').click();
  await expect(home.days).toHaveCount(7);
  await home.go('30 days');
  await expect(home.days).toHaveCount(30);
  // The response can arrive while the period buttons are still swapping colors.
  await page.getByRole('group', { name: 'Forecast period' }).evaluate(async (group) => {
    await Promise.all(
      group.getAnimations({ subtree: true }).map((animation) => animation.finished),
    );
  });
  expect(await home.accessibilityIssues()).toEqual([]);
  await home.go('7 days');
  await expect(home.days).toHaveCount(7);
});
