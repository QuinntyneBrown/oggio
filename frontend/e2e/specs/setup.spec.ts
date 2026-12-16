// Acceptance Test
// Traces to: L2-005, L2-006, L2-008, L2-013, L2-014, L2-015, L2-017, L2-023, L2-030, L2-038
// Description: Adjust the travel limit by keyboard and resume from a draft.
import { expect, test } from '../fixtures/app';
test('sets up a family, skips faith and reaches Today', async ({ welcome, setup, today, page }) => {
  await welcome.open();
  await welcome.start();
  await setup.answer.fill('Ada');
  await setup.chooseRadio('Me, a partner and kids');
  await expect(setup.continue).toBeDisabled();
  await setup.enter('Jo');
  await expect(setup.answer).toHaveAttribute('inputmode', 'numeric');
  // An age box is sized to a short number, not the whole question column (#29).
  expect((await setup.answer.boundingBox())!.width).toBeLessThanOrEqual(120);
  await setup.enter('32');
  await expect(setup.options).toHaveCount(9);
  await setup.choose('Live music');
  await expect(setup.continue).toBeDisabled();
  await setup.enter('Mia');
  await expect(setup.answer).toHaveAttribute('inputmode', 'numeric');
  await setup.enter('0');
  await expect(setup.option('Science')).toBeHidden();
  await setup.more.click();
  await expect(setup.options).toHaveCount(15);
  await setup.toggle('Science');
  await page.reload();
  await expect(setup.option('Science')).toHaveAttribute('aria-pressed', 'true');
  await setup.toggle('Science');
  await expect(setup.option('Science')).toHaveAttribute('aria-pressed', 'false');
  await setup.choose('Swimming');
  await setup.chooseRadio('No');
  await expect(setup.continue).toBeDisabled();
  await setup.skipQuestion();
  await setup.enter('Toronto');
  await setup.chooseRadio('One');
  const slider = setup.slider("Furthest you'll drive");
  await expect(slider).toHaveValue('25');
  await expect(page.getByText(/About 10 km each way/)).toBeVisible();
  await slider.press('ArrowRight');
  await expect(slider).toHaveAttribute('aria-valuetext', '30 minutes');
  await expect(page.getByText(/About 12 km each way/)).toBeVisible();
  await page.reload();
  await expect(slider).toHaveValue('30');
  await expect(await setup.accessibilityIssues()).toEqual([]);
  const saved = page.waitForRequest('**/api/steps/travel');
  await setup.next();
  expect((await saved).postDataJSON()).toEqual(['30']);
  await setup.noPlans.click();
  await expect(today.heading('One good thing today, Ada.')).toBeVisible();
  await expect(today.text("You're all set, Ada. Here's today.")).toBeVisible();
  await today.ok.click();
  await page.reload();
  await expect(today.heading('One good thing today, Ada.')).toBeVisible();
  await expect(today.ok).not.toBeVisible();
});
