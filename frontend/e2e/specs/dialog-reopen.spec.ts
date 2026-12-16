// Acceptance Test
// Traces to: L2-087
// Description: A dialog opens again even if the person asks before the browser reports it closed.
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

test('opens the plan editor again straight after Escape', async ({ plans }) => {
  await plans.open();
  await expect(plans.empty).toBeVisible();
  for (let i = 0; i < 3; i++) {
    await plans.add.press('Enter');
    await expect(plans.editor.activity).toBeVisible();
    await plans.editor.closeAndReopenAtOnce('Add a plan');
    await expect(plans.editor.activity).toBeVisible();
    await plans.editor.activity.fill('Swim team');
    await plans.page.keyboard.press('Escape');
    await expect(plans.editor.activity).toBeHidden();
    await expect(plans.add).toBeFocused();
  }
});
