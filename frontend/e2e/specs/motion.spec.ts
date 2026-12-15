// Acceptance Test
// Traces to: L2-081, L2-087
// Description: Dialogs and messages ease in, or appear without movement when motion is reduced.
import { expect, test } from '../fixtures/app';
import { expectEntrance, motionChoices } from '../fixtures/motion';

for (const reducedMotion of motionChoices) {
  for (const width of [390, 1280]) {
    test.describe(`${reducedMotion} at ${width}px`, () => {
      test.use({ complete: true, reducedMotion, viewport: { width, height: 900 } });

      test('opens the plan editor, saves and shows a message', async ({ plans }) => {
        await plans.recordMotion();
        await plans.open();
        await expect(plans.title).toBeVisible();
        await plans.motion();
        await plans.add.press('Enter');
        await expect(plans.editor.activity).toBeVisible();
        await expectEntrance(plans, 'dialog__panel', reducedMotion);
        await plans.page.keyboard.press('Escape');
        await expect(plans.editor.activity).toBeHidden();
        await expect(plans.add).toBeFocused();
        await plans.add.press('Enter');
        await plans.editor.addPlan({ name: 'Swim team' });
        await expect(plans.editor.activity).toBeHidden();
        await expect(plans.status.filter({ hasText: 'Plan added' })).toBeVisible();
        await expectEntrance(plans, 'toast', reducedMotion);
      });

      test('opens and closes the deletion dialog', async ({ household }) => {
        const { privacy } = household;
        await household.recordMotion();
        await household.open();
        await expect(household.headline).toBeVisible();
        await household.motion();
        await privacy.deleteEverything.press('Enter');
        await expect(privacy.confirm).toBeVisible();
        await expectEntrance(household, 'dialog__panel', reducedMotion);
        await privacy.cancel.press('Enter');
        await expect(privacy.dialog).toBeHidden();
        await expect(privacy.deleteEverything).toBeFocused();
      });
    });
  }
}
