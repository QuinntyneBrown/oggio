// Acceptance Test
// Traces to: L2-085, L2-089, L2-114
// Description: Every Admin control has a 44 by 44 px area of its own, clear of its neighbours.
import { expect, test } from '../fixtures/admin-images';
import { expectFullTargets } from '../fixtures/targets';

for (const width of [320, 390, 768, 1280]) {
  test.describe(`at ${width}px`, () => {
    test.use({ viewport: { width, height: 844 }, reducedMotion: 'reduce' });

    test('events, menu, gallery and upload', async ({ events, images, picture }) => {
      await events.open();
      await expect(events.rows).toHaveCount(5);
      await expectFullTargets(events, 'Events', ['Search events', 'Actions for Storytime']);
      await events.keyboardMenu('Family print workshop');
      await expect(events.manage).toBeFocused();
      await expectFullTargets(events, 'Menu', ['Manage images']);
      await events.menuKey('Escape');
      await events.search('zebra');
      await expect(events.rows).toHaveCount(0);
      await expectFullTargets(events, 'No events', ['Clear search and filters']);
      await images.visit('seashore');
      await images.choose('Child holding a crab');
      await expect(images.detailsHeading).toBeVisible();
      await expectFullTargets(images, 'Image details', ['Alt text', 'Delete image']);
      await images.visit('lanterns');
      await images.startUpload();
      await images.upload.choose(await picture('park.jpg'));
      await expect(images.upload.add).toHaveText('Add 1 image');
      await expectFullTargets(images, 'Upload', ['Remove park.jpg', 'Add 1 image']);
    });

    test('home page, members and sign-in', async ({ api, shell, home, accounts, signIn }) => {
      await home.open();
      await home.select('Family print workshop');
      await expect(home.publishButton).toBeVisible();
      await expectFullTargets(home, 'Home page', ['Desktop', 'Phone', 'Put it live']);
      await accounts.open();
      await expect(accounts.members).toHaveCount(2);
      await expectFullTargets(accounts, 'Admins', ['Invite admin', 'Remove Tom Okafor']);
      await shell.openAccount();
      await expectFullTargets(accounts, 'Account panel', ['Sign out']);
      await accounts.escape();
      await accounts.startInvitation();
      await expect(accounts.invitation).toBeVisible();
      await expectFullTargets(accounts, 'Invitation', ['Google account email', 'Cancel', 'Close']);
      api.session.me = null;
      await signIn.visit();
      await expect(signIn.google).toBeEnabled();
      await expectFullTargets(signIn, 'Sign in', ['Continue with Google']);
    });
  });
}
