// Acceptance Test
// Traces to: L2-004, L2-066, L2-070, L2-071, L2-072, L2-083, L2-086, L2-087
// Description: Confirm deletion, preserve the household on failure and show the receipt just once.
import { expect, test } from '../fixtures/app';

test('confirms deletion and removes the current draft', async ({ welcome, setup, page }) => {
  await welcome.open();
  await welcome.start();
  await setup.answer.fill('Ada');
  await setup.privacy.privacy.click();
  await setup.privacy.confirm.click();
  await expect(welcome.deleted).toBeVisible();
  await expect(welcome.findEvents).toBeVisible();
  await expect
    .poll(async () => {
      const toast = (await welcome.deleted.boundingBox())!;
      return toast.y + toast.height;
    })
    .toBeLessThanOrEqual((await welcome.footer.boundingBox())!.y);
  expect(await welcome.accessibilityIssues()).toEqual([]);
  expect(await page.evaluate(() => sessionStorage.getItem('draft.about'))).toBeNull();
  await page.reload();
  await expect(welcome.findEvents).toBeVisible();
  await expect(page.getByText(/Everything's deleted/)).toBeHidden();
  await welcome.start();
  await expect(setup.answer).toHaveValue('');
});

test.describe('completed household', () => {
  test.use({ complete: true });
  test('locks the confirmation while deleting', async ({ household, welcome, page }) => {
    await page.setViewportSize({ width: 768, height: 1024 });
    await page.emulateMedia({ colorScheme: 'dark' });
    const { privacy } = household;
    await household.open();
    await privacy.deleteEverything.click();
    const dialog = privacy.confirmDialog;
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
    await privacy.confirm.click();
    await expect(privacy.deleting).toBeDisabled();
    await expect(privacy.cancel).toBeDisabled();
    await page.keyboard.press('Escape');
    await page.mouse.click(5, 5);
    await expect(dialog).toBeVisible();
    release();
    await expect(welcome.deleted).toBeVisible();
    await expect
      .poll(async () => {
        const toast = (await welcome.deleted.boundingBox())!;
        return page.viewportSize()!.height - (toast.y + toast.height);
      })
      .toBeCloseTo(40, 0);
    expect(await welcome.accessibilityIssues()).toEqual([]);
  });
});
