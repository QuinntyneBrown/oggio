// Acceptance Test
// Traces to: L2-081, L2-087, L2-114
// Description: Admin panels, menus, dialogs and messages follow the same motion rules.
import { expect, test } from '../fixtures/admin';
import { expectEntrance, motionChoices } from '../fixtures/motion';

for (const reducedMotion of motionChoices) {
  for (const width of [390, 1280]) {
    test.describe(`${reducedMotion} at ${width}px`, () => {
      test.use({ reducedMotion });

      test('opens the account panel and an event menu', async ({ shell, events }) => {
        await shell.fit(width);
        await shell.recordMotion();
        await events.open();
        await expect(events.rows).toHaveCount(5);
        await shell.motion();
        await shell.openAccountByKeyboard();
        await expect(shell.accountPanel).toBeVisible();
        await expectEntrance(shell, 'account-panel', reducedMotion);
        await shell.dismissAccount();
        await expect(shell.accountPanel).toBeHidden();
        await expect(shell.account).toBeFocused();
        await events.keyboardMenu('Family print workshop');
        await expect(events.manage).toBeFocused();
        await expectEntrance(events, 'menu', reducedMotion);
        await events.menuKey('Escape');
        await expect(events.actions('Family print workshop')).toBeFocused();
      });

      test('opens image details and a confirmation, then reports the result', async ({
        images,
      }) => {
        await images.fit(width);
        await images.recordMotion();
        await images.visit('seashore');
        await expect(images.photos).toHaveCount(3);
        await images.motion();
        await images.hover('Child holding a crab');
        await images.chooseWithKeyboard('Child holding a crab');
        await expect(images.detailsHeading).toBeVisible();
        if (width < 992) await expectEntrance(images, 'dialog__panel', reducedMotion);
        await images.requestDeletion();
        await expect(images.confirmation).toBeVisible();
        await expectEntrance(images, 'dialog__panel', reducedMotion);
        await images.deleteImage();
        await expect(images.notice).toContainText('Image deleted.');
        await expectEntrance(images, 'toast', reducedMotion);
        await images.undoByKeyboard();
        await expect(images.photo('Child holding a crab')).toBeFocused();
      });
    });
  }
}

test.describe('reduced motion and a pointer', () => {
  test.use({ reducedMotion: 'reduce' });

  test('leaves a photo in place when the pointer is over it', async ({ images }) => {
    await images.fit(1280);
    await images.visit('seashore');
    await images.hover('Child holding a crab');
    await expect(images.picture('Child holding a crab')).toHaveCSS('transform', 'none');
  });
});
