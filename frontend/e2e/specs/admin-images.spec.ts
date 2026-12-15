// Acceptance Test
// Traces to: L2-116
// Description: Upload, describe, change, delete and restore event photos.
import { resolve } from 'node:path';
import { expect, test } from '../fixtures/admin-images';
import { photos } from '../fixtures/admin-api';

test('fixes missing alt text and retries a failed live cover change without losing the previous cover', async ({
  api,
  images,
}) => {
  await images.visit('seashore');
  await expect(images.heading('3 images')).toBeVisible();
  await expect(images.warning).toBeVisible();
  for (const width of [320, 390, 768, 1024, 1280]) await images.fit(width);
  await images.checkAccessibility();
  await images.choose('Image 3 without alt text');
  await expect(images.detailsHeading).toBeVisible();
  await expect(images.setCover).toBeDisabled();
  await expect(images.alt).toHaveAttribute('maxlength', '140');
  await images.editAlt('Tide pools at low tide');
  await expect(images.setCover).toBeDisabled();
  await api.failNext('events/seashore/images/s3/alt', 400, 'Please describe the picture.');
  await images.saveAlt();
  await expect(images.alert).toContainText('Please describe the picture.');
  await expect(images.alt).toHaveValue('Tide pools at low tide');
  await images.saveAlt();
  await expect(images.notice).toContainText('Alt text saved.');
  await expect(images.warning).toBeHidden();
  const updated = images.photo('Tide pools at low tide');
  await expect(updated).toBeVisible();
  await api.failNext('events/seashore/images/s3/cover', 409, 'The cover changed. Try again.');
  await images.makeCover();
  await expect(images.alert).toContainText('The cover changed. Try again.');
  await expect(images.photo('Family at the rock pools')).toContainText('Cover');
  await images.makeCover();
  await expect(images.notice).toContainText('New cover set.');
  await expect(updated).toContainText('Cover');
  await expect(images.text('Home page, desktop')).toBeVisible();
  await images.reload();
  await expect(updated).toContainText('Cover');
});

test('cancels a cover deletion, promotes the next described photo and restores the live cover', async ({
  api,
  images,
}) => {
  await images.fit(1280);
  await images.visit('seashore');
  const cover = images.photo('Family at the rock pools');
  await images.choose('Family at the rock pools');
  await images.requestDeletion();
  await expect(images.confirmation).toHaveAccessibleName('Delete the cover image?');
  await expect(images.confirmation).toContainText('The home page changes with it.');
  await images.keepImage();
  await expect(images.confirmation).toBeHidden();
  expect(api.data.events[0].images).toHaveLength(3);
  await images.requestDeletion();
  await images.deleteImage();
  await expect(images.heading('2 images')).toBeVisible();
  await expect(cover).toHaveCount(0);
  await expect(images.photo('Child holding a crab')).toContainText('Cover');
  await expect(images.notice).toContainText('Image deleted.');
  await images.undoDeletion();
  await expect(cover).toContainText('Cover');
  await expect(images.notice).toContainText('Image restored.');
  await images.reload();
  await expect(cover).toContainText('Cover');
});

test('edits in a phone dialog and keeps the last usable cover on the live event', async ({
  api,
  images,
}) => {
  api.data.defaultId = 'print';
  await images.visit('print');
  await images.choose('Children printing with paint');
  await expect(images.sheet).toBeVisible();
  await images.checkAccessibility();
  await images.requestDeletion();
  await expect(images.confirmation).toContainText('Choose another home page event');
  await expect(images.confirmDelete).toBeDisabled();
  await images.keepImage();
  await images.editAlt('A child paints a print');
  await images.saveAlt();
  await expect(images.sheet).toBeHidden();
  await expect(images.photo('A child paints a print')).toContainText('Cover');
  expect(api.requests).not.toContain('DELETE /api/admin/events/print/images/p1');
});

test('rejects unsuitable files, submits a valid image and waits for the server to finish', async ({
  api,
  admin,
  page,
}) => {
  await admin.open('/events/lanterns/images');
  await expect(admin.heading('No images yet')).toBeVisible();
  await admin.button('Upload images').first().click();
  const upload = page.getByRole('dialog', { name: 'Upload images' });
  const file = upload.getByLabel('Choose photos');
  await file.setInputFiles({
    name: 'notes.txt',
    mimeType: 'text/plain',
    buffer: Buffer.from('notes'),
  });
  await expect(admin.alert).toContainText('Choose a JPG or PNG');
  await admin.button('Remove notes.txt').click();
  await file.setInputFiles(resolve(photos, 's1.jpg'));
  await expect(admin.alert).toContainText('at least 1600 px wide');
  await admin.button('Remove s1.jpg').click();
  await file.setInputFiles(resolve('../docs/videos/assets/wide-ahead-default.png'));
  await expect(admin.button('Add 1 image')).toBeEnabled();
  await admin.checkAccessibility();
  const release = await api.hold('events/lanterns/images');
  try {
    await admin.button('Add 1 image').click();
    await expect(upload.getByRole('progressbar')).toBeVisible();
    await expect(admin.button('Cancel')).toBeDisabled();
  } finally {
    release();
  }
  await expect(upload).toBeHidden();
  await expect(admin.heading('1 image')).toBeVisible();
  await expect(page.getByRole('button', { name: /Image 1 without alt text/ })).toBeVisible();
  expect(
    api.requests.filter((item) => item === 'POST /api/admin/events/lanterns/images'),
  ).toHaveLength(1);
});

test('loads the image manager, retries a failed request and follows the events link', async ({
  images,
  api,
}) => {
  await api.failNext('events');
  const release = await api.hold('events');
  try {
    await images.visit('seashore');
    await expect(images.status).toContainText('Loading events');
    await expect(images.status).toHaveAttribute('aria-busy', 'true');
    await expect(images.photos).toHaveCount(0);
  } finally {
    release();
  }
  await expect(images.alert).toContainText('Couldn’t load events');
  await images.retryLoading();
  await expect(images.title).toHaveText('Seashore safari');
  await expect(images.eventsTab).toHaveAttribute('aria-current', 'page');
  await expect(images.banner).toBeVisible();
  await expect(images.draft).toBeHidden();
  await expect(images.text('Sat 13 Jun · 10:00 AM – 11:00 AM · Hove Lagoon')).toBeVisible();
  await expect(images.photos).toHaveCount(3);
  await expect(images.photo('Family at the rock pools')).toContainText('Cover');
  await expect(images.photo('Image 3 without alt text')).toContainText('No alt');
  await expect(images.addMore).toBeEnabled();
  await images.goBack();
  await images.expectPath('/events');
  await expect(images.title).toBeFocused();
});

test('identifies a draft event and its single cover without a live badge', async ({ images }) => {
  await images.visit('story');
  await expect(images.title).toHaveText('Storytime');
  await expect(images.draft).toBeVisible();
  await expect(images.banner).toBeHidden();
  await expect(images.heading('1 image')).toBeVisible();
  await expect(images.photo('Storytelling circle')).toContainText('Cover');
  await expect(images.text('Choose a cover for this event')).toBeVisible();
});

test('returns to the catalogue from an unavailable event', async ({ images }) => {
  await images.visit('unknown');
  await expect(images.title).toHaveText('Event unavailable');
  await expect(images.photos).toHaveCount(0);
  await expect(images.addMore).toBeHidden();
  await images.returnFromMissingEvent();
  await images.expectPath('/events');
  await expect(images.text('Seashore safari')).toBeVisible();
});

test('selects, switches and closes image details, with the same photo and crops across breakpoints', async ({
  images,
}) => {
  await images.fit(1280);
  await images.visit('seashore');
  await expect(images.panel).toContainText('Pick an image');
  const first = images.photo('Family at the rock pools');
  await images.chooseWithKeyboard('Family at the rock pools');
  await expect(first).toHaveAttribute('aria-pressed', 'true');
  await expect(images.panel).toContainText('This is the cover');
  await expect(images.panel).toContainText('1280 × 800 · 280 KB');
  await expect(images.panel).toContainText('Priya Shah, 11 Jun');
  await expect(images.wideCrop).toHaveCSS('aspect-ratio', '21 / 9');
  await expect(images.phoneCrop).toHaveCSS('aspect-ratio', '4 / 3');
  await expect(images.wideCrop).toHaveAttribute('src', '/api/admin/photos/s1');
  await expect(images.phoneCrop).toHaveAttribute('src', '/api/admin/photos/s1');
  await images.choose('Child holding a crab');
  await expect(first).toHaveAttribute('aria-pressed', 'false');
  await expect(images.panel).toContainText('Wide screens');
  await expect(images.alt).toHaveValue('Child holding a crab');
  await expect(images.wideCrop).toHaveAttribute('src', '/api/admin/photos/s2');
  await images.closeDetails();
  await expect(images.detailsHeading).toBeHidden();
  await images.choose('Child holding a crab');
  await images.choose('Child holding a crab');
  await expect(images.detailsHeading).toBeHidden();
  await images.fit(991);
  await images.chooseWithKeyboard('Family at the rock pools');
  await expect(images.sheet).toBeVisible();
  await expect(images.panel).toBeHidden();
  await images.editAlt('An unsaved change');
  await images.escape();
  await expect(images.sheet).toBeHidden();
  await expect(first).toBeFocused();
  await images.fit(992);
  await images.choose('Family at the rock pools');
  await expect(images.alt).toHaveValue('Family at the rock pools');
});

test('rejects blank and unchanged descriptions, trims saves and blocks conflicting edits while saving', async ({
  images,
  api,
}) => {
  await images.fit(1280);
  await images.visit('seashore');
  await images.choose('Child holding a crab');
  await expect(images.save).toBeDisabled();
  await images.editAlt('  Child holding a crab  ');
  await expect(images.save).toBeDisabled();
  await images.editAlt('   ');
  await expect(images.alt).toHaveAttribute('aria-invalid', 'true');
  await expect(images.save).toBeDisabled();
  await expect(images.setCover).toBeDisabled();
  await expect(images.text('Needed before this image can be the cover.')).toBeVisible();
  await images.editAlt('a'.repeat(145));
  await expect(images.alt).toHaveValue('a'.repeat(140));
  await expect(images.text('140 / 140 · read aloud by screen readers')).toBeVisible();
  await images.editAlt('  Child beside the sea  ');
  const release = await api.hold('events/seashore/images/s2/alt');
  try {
    await images.saveAlt();
    await expect(images.alt).toBeDisabled();
    await expect(images.save).toBeDisabled();
    await expect(images.closePanel).toBeDisabled();
    await expect(images.uploadButton).toBeDisabled();
    await expect(images.addMore).toBeDisabled();
    await images.choose('Family at the rock pools');
    await expect(images.alt).toHaveValue('  Child beside the sea  ');
  } finally {
    release();
  }
  await expect(images.notice).toContainText('Alt text saved.');
  await expect(images.photo('Child beside the sea')).toHaveAttribute('aria-pressed', 'true');
  expect(api.data.events[0].images[1].alt).toEqual('Child beside the sea');
  await images.dismissNotice();
  await expect(images.notice).toBeHidden();
  await expect(images.setCover).toBeEnabled();
});

test('keeps ordinary deletion reversible and explains a rejected Undo', async ({ images, api }) => {
  await images.visit('seashore');
  await images.choose('Child holding a crab');
  await images.requestDeletion();
  await expect(images.confirmation).toHaveAccessibleName('Delete this image?');
  await expect(images.confirmation).toContainText('It comes off the event straight away.');
  await images.escape();
  await expect(images.confirmation).toBeHidden();
  await expect(images.sheet).toBeVisible();
  expect(api.requests).not.toContain('DELETE /api/admin/events/seashore/images/s2');
  await images.requestDeletion();
  await api.failNext('events/seashore/images/s2', 503);
  await images.deleteImage();
  await expect(images.confirmation).toContainText('Couldn’t save your changes. Please try again.');
  expect(api.data.events[0].images).toHaveLength(3);
  const release = await api.hold('events/seashore/images/s2');
  try {
    await images.deleteImage();
    await expect(images.confirmDelete).toBeDisabled();
    await expect(images.keep).toBeDisabled();
    await images.escape();
    await expect(images.confirmation).toBeVisible();
  } finally {
    release();
  }
  await expect(images.photo('Child holding a crab')).toHaveCount(0);
  await expect(images.photo('Family at the rock pools')).toContainText('Cover');
  await api.failNext(
    'events/seashore/images/s2/restore',
    409,
    'The time to undo this deletion has passed.',
  );
  await images.undoDeletion();
  await expect(images.alert).toContainText('The time to undo this deletion has passed.');
  await expect(images.undo).toBeHidden();
  await images.dismissNotice();
  await expect(images.alert).toBeHidden();
  await images.reload();
  await expect(images.heading('2 images')).toBeVisible();
});

test('allows a non-live gallery to lose its last photo and restores it with Undo', async ({
  images,
}) => {
  await images.visit('print');
  await images.choose('Children printing with paint');
  await images.requestDeletion();
  await expect(images.confirmation).toContainText('This is the only image.');
  await expect(images.confirmDelete).toBeEnabled();
  await images.deleteImage();
  await expect(images.empty).toBeVisible();
  await images.undoDeletion();
  await expect(images.photo('Children printing with paint')).toContainText('Cover');
  await expect(images.empty).toBeHidden();
});

test('does not replace a live cover with an undescribed alternative', async ({ images, api }) => {
  const current = api.data.events[0];
  current.images[1].alt = '';
  await images.visit('seashore');
  await expect(images.text('2 images need alt text.')).toBeVisible();
  await images.choose('Family at the rock pools');
  await images.requestDeletion();
  await expect(images.confirmDelete).toBeDisabled();
  await expect(images.confirmation).toContainText('add another photo with alt text');
  await images.keepImage();
  await images.escape();
  await expect(images.photo('Family at the rock pools')).toContainText('Cover');
});
