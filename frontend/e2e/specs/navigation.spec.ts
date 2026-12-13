// Acceptance Test
// Traces to: L2-075, L2-021
import { test } from '../fixtures/app';
import { expect } from '@playwright/test';

test.use({ complete: true });

test('opens household privacy and preserves legacy links', async ({ home, page }) => {
  await home.open();
  await home.link('Household').click();
  await expect(home.heading('Your household')).toBeVisible();
  await home.go('Privacy');
  await expect(page.getByRole('dialog')).toBeVisible();
  await home.go('Close');
  for (const [old, current] of [
    ['forecast', 'ahead'],
    ['commitments', 'plans'],
  ]) {
    await page.goto('/' + old);
    await expect(page).toHaveURL('/' + current);
  }
});
