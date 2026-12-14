// Acceptance Test
// Traces to: L2-005, L2-006, L2-008, L2-013, L2-023, L2-038
// Description: Adjust the travel limit by keyboard and resume from a draft.
import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test('sets up a family, skips faith and reaches Today', async ({ home, page }) => {
  await home.open();
  await home.enter('Ada');
  await page.getByRole('radio', { name: 'Me, a partner and kids' }).check();
  await home.go();
  await home.enter('Jo');
  await home.enter('32');
  await home.choose('Music');
  await home.enter('Mia');
  await home.enter('6');
  await home.go('Science');
  await home.choose('Swimming');
  await home.choose('No');
  await home.go('Skip this question');
  await home.enter('Toronto');
  await home.choose('One');
  const slider = page.getByRole('slider', { name: "Furthest you'll drive" });
  await expect(slider).toHaveValue('25');
  await expect(page.getByText(/About 10 km each way/)).toBeVisible();
  await slider.press('ArrowRight');
  await expect(slider).toHaveAttribute('aria-valuetext', '30 minutes');
  await expect(page.getByText(/About 12 km each way/)).toBeVisible();
  await page.reload();
  await expect(slider).toHaveValue('30');
  await expect(await home.accessibilityIssues()).toEqual([]);
  const saved = page.waitForRequest('**/api/steps/travel');
  await home.go();
  expect((await saved).postDataJSON()).toEqual(['30']);
  await home.go('Skip');
  await expect(home.heading('One good thing today, Ada.')).toBeVisible();
  await expect(home.plan('You’re all set, Ada. Here’s today.')).toBeVisible();
  await home.go('OK');
  await page.reload();
  await expect(home.heading('One good thing today, Ada.')).toBeVisible();
  await expect(home.button('OK')).not.toBeVisible();
});
