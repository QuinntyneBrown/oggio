// Acceptance Test
// Traces to: L2-005, L2-006, L2-008, L2-013, L2-014, L2-015, L2-017, L2-023, L2-030, L2-038
// Description: Adjust the travel limit by keyboard and resume from a draft.
import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test('sets up a family, skips faith and reaches Today', async ({ home, page }) => {
  await home.open();
  await home.go('Get started');
  await home.enter('Ada');
  await page.getByRole('radio', { name: 'Me, a partner and kids' }).check();
  await home.go();
  await expect(home.button('Continue')).toBeDisabled();
  await home.enter('Jo');
  await expect(home.answer).toHaveAttribute('inputmode', 'numeric');
  // An age box is sized to a short number, not the whole question column (#29).
  expect((await home.answer.boundingBox())!.width).toBeLessThanOrEqual(120);
  await home.enter('32');
  await expect(page.locator('button[aria-pressed]')).toHaveCount(9);
  await home.choose('Live music');
  await expect(home.button('Continue')).toBeDisabled();
  await home.enter('Mia');
  await expect(home.answer).toHaveAttribute('inputmode', 'numeric');
  await home.enter('0');
  await expect(home.button('Science')).toBeHidden();
  await home.go('More…');
  await expect(page.locator('button[aria-pressed]')).toHaveCount(15);
  await home.go('Science');
  await page.reload();
  await expect(home.button('Science')).toHaveAttribute('aria-pressed', 'true');
  await home.go('Science');
  await expect(home.button('Science')).toHaveAttribute('aria-pressed', 'false');
  await home.choose('Swimming');
  await home.chooseRadio('No');
  await expect(home.button('Continue')).toBeDisabled();
  await home.go('Skip this question');
  await home.enter('Toronto');
  await home.chooseRadio('One');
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
  await home.go('No regular plans — finish');
  await expect(home.heading('One good thing today, Ada.')).toBeVisible();
  await expect(home.plan("You're all set, Ada. Here's today.")).toBeVisible();
  await home.go('OK');
  await page.reload();
  await expect(home.heading('One good thing today, Ada.')).toBeVisible();
  await expect(home.button('OK')).not.toBeVisible();
});
