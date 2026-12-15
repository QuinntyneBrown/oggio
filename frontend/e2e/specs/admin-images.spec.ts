// Acceptance Test
// Traces to: L2-116
// Description: Upload, describe, change, delete and restore event photos.
import { resolve } from 'node:path';
import { expect, test } from '../fixtures/admin-images';
import { photos } from '../fixtures/admin-api';

test('edits missing alt text, sets a cover and undoes a confirmed deletion', async ({
  api,
  admin,
  page,
}) => {
  await admin.open('/events/seashore/images');
  await expect(admin.heading('3 images')).toBeVisible();
  await expect(admin.text('1 image needs alt text.')).toBeVisible();
  for (const width of [320, 390, 768, 1024, 1280]) await admin.fit(width);
  await admin.checkAccessibility();
  await page.getByRole('button', { name: /Image 3 without alt text/ }).click();
  await expect(admin.heading('Image details')).toBeVisible();
  await expect(admin.button('Make cover')).toBeDisabled();
  const alt = page.getByRole('textbox', { name: 'Alt text' });
  await expect(alt).toHaveAttribute('maxlength', '140');
  await alt.fill('Tide pools at low tide');
  await expect(admin.button('Make cover')).toBeDisabled();
  await api.failNext('events/seashore/images/s3/alt', 400, 'Please describe the picture.');
  await admin.button('Save alt text').click();
  await expect(admin.alert).toContainText('Please describe the picture.');
  await expect(alt).toHaveValue('Tide pools at low tide');
  await admin.button('Save alt text').click();
  await expect(admin.status.filter({ hasText: 'Alt text saved' })).toBeVisible();
  const updated = page.getByRole('button', { name: /Tide pools at low tide/ });
  await expect(updated).toBeVisible();
  await admin.button('Make cover').click();
  await expect(updated).toContainText('Cover');
  await expect(admin.text('Home page, desktop')).toBeVisible();
  await admin.button('Delete image').click();
  await expect(admin.confirmation).toContainText('Delete the cover image?');
  await admin.button('Keep it').click();
  await expect(admin.confirmation).toBeHidden();
  expect(api.data.events[0].images).toHaveLength(3);
  await admin.button('Delete image').click();
  await admin.confirmation.getByRole('button', { name: 'Delete image' }).click();
  await expect(admin.heading('2 images')).toBeVisible();
  await expect(updated).toHaveCount(0);
  await admin.button('Undo').click();
  await expect(updated).toContainText('Cover');
  await expect(admin.status).toContainText('Image restored');
  await page.reload();
  await expect(updated).toContainText('Cover');
});

test('edits in a phone dialog and keeps the last usable cover on the live event', async ({
  api,
  admin,
  page,
}) => {
  api.data.defaultId = 'print';
  await admin.open('/events/print/images');
  await page.getByRole('button', { name: /Children printing with paint/ }).click();
  const details = page.getByRole('dialog', { name: 'Image details' });
  await expect(details).toBeVisible();
  await admin.checkAccessibility();
  await admin.button('Delete image').click();
  await expect(admin.confirmation).toContainText('Choose another home page event');
  await expect(admin.confirmation.getByRole('button', { name: 'Delete image' })).toBeDisabled();
  await admin.button('Keep it').click();
  await details.getByRole('textbox', { name: 'Alt text' }).fill('A child paints a print');
  await admin.button('Save alt text').click();
  await expect(details).toBeHidden();
  await expect(page.getByRole('button', { name: /A child paints a print/ })).toBeVisible();
  expect(api.requests.filter((request) => request.startsWith('DELETE'))).toEqual([]);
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
