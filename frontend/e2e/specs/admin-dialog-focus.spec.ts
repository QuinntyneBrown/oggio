// Acceptance Test
// Traces to: L2-087, L2-116, L2-117, L2-118
// Description: Admin dialogs take focus, keep Tab inside, hold while busy and give focus back.
import { expect, test } from '../fixtures/admin';
import { expectCycle } from '../fixtures/dialogs';

const tom = 'tom@example.org';

test('the invitation cycles, ignores Escape while sending and starts blank after a backdrop click', async ({
  accounts,
  api,
}) => {
  await accounts.open();
  await accounts.openInvitationByKeyboard();
  await expect(accounts.invitation).toBeVisible();
  await expectCycle(accounts, [
    'Close',
    'Google account email',
    'Editor Manages event images and picks the home page event.',
    'Cancel',
  ]);
  await accounts.enterEmail('new@example.org');
  await accounts.chooseOwner();
  await accounts.clickOutsideDialog();
  await expect(accounts.invitation).toBeHidden();
  await expect(accounts.invite).toBeFocused();
  expect(api.requests).not.toContain('POST /api/admin/admins');
  await accounts.openInvitationByKeyboard();
  await expect(accounts.editor).toBeChecked();
  await expect(accounts.owner).not.toBeChecked();
  await expect(accounts.email).toHaveValue('');
  await expect(accounts.send).toBeDisabled();

  await accounts.enterEmail('new@example.org');
  const release = await api.hold('admins');
  await accounts.submitEmail();
  await expect(accounts.send).toBeDisabled();
  for (let i = 0; i < 3; i++) {
    await accounts.escape();
    await expect(accounts.invitation).toBeVisible();
  }
  await accounts.clickOutsideDialog();
  await expect(accounts.invitation).toBeVisible();
  release();
  await expect(accounts.invitation).toBeHidden();
  await expect(accounts.invite).toBeFocused();
});

test('a removal cycles, returns to its button, and moves to the title once the member is gone', async ({
  accounts,
}) => {
  await accounts.open();
  await accounts.openRemovalByKeyboard(tom);
  await expect(accounts.confirmation).toBeVisible();
  await expectCycle(accounts, ['Close', 'Cancel', 'Remove access']);
  await accounts.escape();
  await expect(accounts.confirmation).toBeHidden();
  await expect(accounts.remove(tom)).toBeFocused();
  await accounts.openRemovalByKeyboard(tom);
  await accounts.removeByKeyboard();
  await expect(accounts.member(tom)).toHaveCount(0);
  await expect(accounts.title).toBeFocused();
});

test('cancelling an invitation moves to the title once the row is gone', async ({
  accounts,
  api,
}) => {
  const email = 'pat@example.org';
  api.members.push({ ...api.members[1], id: 'pending', email, name: 'Pat Taylor', pending: true });
  await accounts.open();
  await accounts.cancelByKeyboard(email);
  await expect(accounts.member(email)).toHaveCount(0);
  await expect(accounts.title).toBeFocused();
});

test('image details hold focus under a deletion and take it back', async ({ images }) => {
  await images.fit(390);
  await images.visit('seashore');
  const crab = 'Child holding a crab';
  await images.chooseWithKeyboard(crab);
  await expect(images.sheet).toBeVisible();
  await expectCycle(images, ['Close', 'Alt text', 'Make cover', 'Delete image']);
  await images.openDeletionByKeyboard();
  await expect(images.confirmation).toBeVisible();
  await expectCycle(images, ['Close', 'Keep it', 'Delete image']);
  await images.escape();
  await expect(images.confirmation).toBeHidden();
  await expect(images.sheet).toBeVisible();
  expect(await images.focusName()).toBe('Delete image');
  await images.escape();
  await expect(images.sheet).toBeHidden();
  await expect(images.photo(crab)).toBeFocused();
});

test('the upload dialog cycles and returns to its button', async ({ images }) => {
  await images.visit('lanterns');
  await expect(images.empty).toBeVisible();
  await images.openUploadByKeyboard();
  const { upload } = images;
  await expect(upload.dialog).toBeVisible();
  await expectCycle(images, [
    'Close',
    'Drop photos here, or choose files JPG or PNG · landscape · at least 1600 px wide · up to 8 MB and 24 megapixels',
    'Cancel',
  ]);
  await images.escape();
  await expect(upload.dialog).toBeHidden();
  await expect(images.uploadButton).toBeFocused();
});

test('publishing from Events returns to the event menu after Escape, a failure and success', async ({
  events,
  api,
}) => {
  const title = 'Family print workshop';
  const open = async () => {
    await events.keyboardMenu(title, 'last');
    await expect(events.feature).toBeFocused();
    await events.menuKey('Enter');
    await expect(events.confirmation).toBeVisible();
  };
  await events.open();
  await open();
  await expectCycle(events, ['Close', 'Cancel', 'Put it live']);
  await events.escape();
  await expect(events.confirmation).toBeHidden();
  await expect(events.actions(title)).toBeFocused();
  await open();
  await api.failNext('home');
  await events.publish.acceptByKeyboard();
  await expect(events.publish.error).toBeVisible();
  await expect(events.publish.submitButton).toBeFocused();
  await events.publish.acceptByKeyboard();
  await expect(events.homeMarker(title)).toBeVisible();
  await expect(events.actions(title)).toBeFocused();
});

test('publishing from Home page returns to its button, or to the new pick once it is live', async ({
  home,
}) => {
  const title = 'Family print workshop';
  await home.open();
  await home.reviewByKeyboard(title);
  await expect(home.confirmation).toBeVisible();
  await expectCycle(home, ['Close', 'Cancel', 'Put it live']);
  await home.escape();
  await expect(home.confirmation).toBeHidden();
  await expect(home.publishButton).toBeFocused();
  await home.discardByKeyboard();
  await expect(home.choice('Seashore safari')).toBeFocused();
  await home.reviewByKeyboard(title);
  await home.publish.acceptByKeyboard();
  await expect(home.live).toBeVisible();
  await expect(home.choice(title)).toBeFocused();
  // The live choice is filtered out of the list, so focus goes to the title.
  await home.select('Seashore safari');
  await home.search('Seashore');
  await home.discardByKeyboard();
  await expect(home.title).toBeFocused();
});
