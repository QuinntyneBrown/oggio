// Acceptance Test
// Traces to: L2-080, L2-089, L2-114
// Description: Text and control edges keep their contrast on every Admin screen in both themes.
import { expect, test } from '../fixtures/admin-images';
import { expectContrast } from '../fixtures/contrast';

for (const colorScheme of ['light', 'dark'] as const) {
  for (const width of [390, 1280]) {
    test.describe(`${colorScheme} at ${width}px`, () => {
      test.use({ colorScheme, viewport: { width, height: 844 }, reducedMotion: 'reduce' });

      test('events, gallery and upload errors', async ({ events, images }) => {
        await events.open();
        await expect(events.rows).toHaveCount(5);
        await expectContrast(events, 'Events', ['Storytime', 'Published', 'Draft', 'No images']);
        await events.search('zebra');
        await expect(events.rows).toHaveCount(0);
        await expectContrast(events, 'No events', ['Try a venue or organiser name instead.']);
        await images.visit('seashore');
        await images.choose('Child holding a crab');
        await images.editAlt(' ');
        await expect(images.alert).toBeVisible();
        await expectContrast(images, 'Alt text error', [
          'Needed before this image can be the cove',
        ]);
        await images.visit('lanterns');
        await images.startUpload();
        await images.upload.choose({
          name: 'notes.txt',
          mimeType: 'text/plain',
          buffer: Buffer.from('notes'),
        });
        await expect(images.upload.error('notes.txt')).toBeVisible();
        await expectContrast(images, 'Upload error', ['Choose a JPG or PNG.']);
      });

      test('home page, members and sign-in', async ({ api, home, accounts, signIn }) => {
        await home.open();
        await home.select('Family print workshop');
        await expect(home.publishButton).toBeVisible();
        await expectContrast(home, 'Home page', ['Put it live', 'Fix in Events']);
        await accounts.open();
        await expect(accounts.members).toHaveCount(2);
        await expectContrast(accounts, 'Admins', ['Owner', 'Editor']);
        await accounts.startInvitation();
        await accounts.enterEmail('x');
        await accounts.leaveEmail();
        await expect(accounts.alert).toBeVisible();
        await expectContrast(accounts, 'Invitation error', ['Enter a valid email address.']);
        api.session.me = null;
        await signIn.visit();
        await expect(signIn.google).toBeEnabled();
        await expectContrast(signIn, 'Sign in', ['Continue with Google']);
      });
    });
  }
}
