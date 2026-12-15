// Acceptance Test
// Traces to: L2-116
// Description: Choose, validate and upload event photos.
import { resolve } from 'node:path';
import { photos } from '../fixtures/admin-api';
import { expect, test } from '../fixtures/admin-images';

test('rejects unsuitable files and waits for the server before adding a valid photo', async ({
  images,
  api,
  picture,
}) => {
  const { upload } = images;
  await images.visit('lanterns');
  await expect(images.empty).toBeVisible();
  await images.startUpload();
  await expect(upload.dialog).toBeVisible();
  await expect(upload.add).toBeDisabled();
  await expect(upload.picker).toHaveAttribute('multiple', '');
  await expect(upload.picker).toHaveAttribute('accept', 'image/jpeg,image/png');
  await upload.choose({ name: 'notes.txt', mimeType: 'text/plain', buffer: Buffer.from('notes') });
  await expect(upload.error('notes.txt')).toHaveText('Choose a JPG or PNG.');
  await upload.remove('notes.txt');
  await upload.choose(resolve(photos, 's1.jpg'));
  await expect(upload.error('s1.jpg')).toContainText('at least 1600 px wide');
  await upload.remove('s1.jpg');
  const name = 'lanterns.png';
  await upload.choose(await picture(name));
  await expect(upload.add).toHaveText('Add 1 image');
  await images.checkAccessibility();
  const release = await api.hold('events/lanterns/images');
  try {
    await upload.submit();
    await expect(upload.progress(name)).toBeVisible();
    await expect(upload.cancelButton).toBeDisabled();
    await expect(upload.closeButton).toBeDisabled();
    await expect(upload.prompt).toBeDisabled();
    await expect(upload.add).toBeDisabled();
    await expect(upload.removeButton(name)).toBeHidden();
    await images.escape();
    await expect(upload.dialog).toBeVisible();
  } finally {
    release();
  }
  await expect(upload.dialog).toBeHidden();
  await expect(images.notice).toContainText('1 image added.');
  await expect(images.heading('1 image')).toBeVisible();
  await expect(images.photo('Image 1 without alt text')).toContainText('No alt');
  expect(api.data.events[2].images).toHaveLength(1);
});

test('drops photos into an empty gallery and the dialog, then makes the first described arrival the cover', async ({
  images,
  api,
  picture,
}) => {
  const { upload } = images;
  await images.visit('lanterns');
  await expect(images.empty).toBeVisible();
  const jpeg = await picture('evening.jpg');
  const png = await picture('lantern.png');
  await images.dropIntoEmptyGallery(jpeg);
  await expect(upload.add).toHaveText('Add 1 image');
  await upload.drop(png);
  await expect(upload.entries).toHaveCount(2);
  await expect(upload.add).toHaveText('Add 2 images');
  await upload.submit();
  await expect(upload.dialog).toBeHidden();
  await expect(images.notice).toContainText('2 images added.');
  await expect(images.text('2 images need alt text.')).toBeVisible();
  await expect(images.photo('Image 1 without alt text')).not.toContainText('Cover');
  expect(Array.from(api.uploads.values(), (file) => file.name)).toEqual([jpeg.name, png.name]);
  await images.choose('Image 2 without alt text');
  await images.editAlt('A red lantern over the path');
  await images.saveAlt();
  await expect(images.photo('A red lantern over the path')).toContainText('Cover');
  await expect(images.warning).toBeVisible();
  await images.reload();
  await expect(images.photo('A red lantern over the path')).toContainText('Cover');
});
