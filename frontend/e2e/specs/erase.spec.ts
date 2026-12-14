// Acceptance Test
// Traces to: L2-004, L2-066, L2-070, L2-071, L2-072, L2-087
// Description: Confirm deletion, preserve the household on failure and show the receipt just once.
import { test } from '../fixtures/app';
import { expect } from '@playwright/test';

test('confirms deletion and removes the current draft', async ({ home, page }) => {
  await home.open();
  await home.go('Get started');
  await home.answer.fill('Ada');
  await home.go('Privacy');
  await home.go('Delete everything');
  await expect(home.plan("Everything's deleted. Your household is gone from Oggio.")).toBeVisible();
  expect(await page.evaluate(() => sessionStorage.getItem('draft.name'))).toBeNull();
  await page.reload();
  await expect(home.button('Get started')).toBeVisible();
  await expect(page.getByText(/Everything's deleted/)).toBeHidden();
  await home.go('Get started');
  await expect(home.answer).toHaveValue('');
});

test.describe('completed household', () => {
  test.use({ complete: true });
  test('locks the confirmation while deleting', async ({ home, page }) => {
    await page.goto('/household');
    await home.go('Delete everything');
    const dialog = page.getByRole('dialog', { name: 'Delete your household?' });
    await expect(dialog).toContainText(
      "This erases Ada, your weekly plans, your location and every pick we've made. You can't undo it — you'd start again from the first question.",
    );
    let release!: () => void;
    const response = new Promise<void>((resolve) => (release = resolve));
    await page.route(
      '**/api/household',
      async (route) => {
        await response;
        await route.fallback();
      },
      { times: 1 },
    );
    await dialog.getByRole('button', { name: 'Delete everything' }).click();
    await expect(home.button('Deleting…')).toBeDisabled();
    await expect(home.button('Cancel')).toBeDisabled();
    await page.keyboard.press('Escape');
    await page.mouse.click(5, 5);
    await expect(dialog).toBeVisible();
    release();
    await expect(
      home.plan("Everything's deleted. Your household is gone from Oggio."),
    ).toBeVisible();
    expect(await home.accessibilityIssues()).toEqual([]);
  });
});
