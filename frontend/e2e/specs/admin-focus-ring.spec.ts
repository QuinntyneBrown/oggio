// Acceptance Test
// Traces to: L2-087, L2-089, L2-114
// Description: Every Admin control shows its whole focus ring at 3:1 or more in both themes.
import { expect, test } from '../fixtures/admin-images';
import { expectClearFocus, expectClearRing } from '../fixtures/focus-ring';

for (const colorScheme of ['light', 'dark'] as const) {
  for (const width of [390, 1280]) {
    test.describe(`${colorScheme} at ${width}px`, () => {
      test.use({
        colorScheme,
        reducedMotion: 'reduce',
        deviceScaleFactor: 2,
        viewport: { width, height: 844 },
      });
      test.slow();

      test('events, their menu and the gallery', async ({ events, images, picture }) => {
        await events.open();
        await expect(events.rows).toHaveCount(5);
        await expectClearFocus(events, 'Events', ['Skip to content', 'Home page', 'All 5']);
        await events.keyboardMenu('Family print workshop');
        await expect(events.manage).toBeFocused();
        await expectClearRing(events, 'Menu');
        await images.visit('seashore');
        await images.choose('Child holding a crab');
        await expect(images.detailsHeading).toBeVisible();
        await expectClearFocus(images, 'Image details', ['Alt text', 'Delete image']);
        if (width < 992) await images.escape();
        await expect(images.sheet).toBeHidden();
        await expectClearFocus(images, 'Gallery', ['Child holding a crab', 'Add more']);
        await images.visit('lanterns');
        await images.startUpload();
        await images.upload.choose(await picture('park.jpg'));
        await expect(images.upload.add).toHaveText('Add 1 image');
        await expectClearFocus(images, 'Upload', ['Remove park.jpg', 'Add 1 image']);
      });

      test('home page, members and sign-in', async ({ api, shell, home, accounts, signIn }) => {
        await home.open();
        await home.select('Family print workshop');
        await expectClearFocus(home, 'Staged pick', ['Desktop', 'Discard', 'Put it live']);
        await accounts.open();
        await expect(accounts.members).toHaveCount(2);
        await shell.openAccount();
        await expectClearFocus(accounts, 'Account panel', ['Invite admin', 'Remove Tom Okafor']);
        await accounts.startInvitation();
        await accounts.enterEmail('x');
        await accounts.leaveEmail();
        await expect(accounts.alert).toBeVisible();
        await expectClearFocus(accounts, 'Invitation with an error', [
          'Google account email',
          'Cancel',
        ]);
        api.session.me = null;
        await signIn.visit();
        await expect(signIn.google).toBeEnabled();
        await expectClearFocus(signIn, 'Sign in', ['Continue with Google']);
      });
    });
  }
}
