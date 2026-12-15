// Acceptance Test
// Traces to: L2-088, L2-116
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
  expect(api.uploadedFileNames).toEqual([jpeg.name, png.name]);
  await images.choose('Image 2 without alt text');
  await images.editAlt('A red lantern over the path');
  await images.saveAlt();
  await expect(images.photo('A red lantern over the path')).toContainText('Cover');
  await expect(images.warning).toBeVisible();
  await images.reload();
  await expect(images.photo('A red lantern over the path')).toContainText('Cover');
});

test('checks bytes, image decoding, orientation and pixel count before submission', async ({
  images,
  api,
  picture,
}) => {
  await images.visit('seashore');
  await images.addImages();
  const { upload } = images;
  await upload.choose([
    { name: 'empty.png', mimeType: 'image/png', buffer: Buffer.alloc(0) },
    { name: 'damaged.jpg', mimeType: 'image/jpeg', buffer: Buffer.from('invalid photo') },
    { name: 'oversize.jpg', mimeType: 'image/jpeg', buffer: Buffer.alloc(8 * 1024 * 1024 + 1) },
    await picture('portrait.png', 1600, 1700),
    await picture('square.jpg', 1600, 1600),
    await picture('poster.jpg', 6001, 4000),
  ]);
  await expect(upload.error('empty.png')).toHaveText('Choose a JPG or PNG.');
  await expect(upload.error('damaged.jpg')).toHaveText('Couldn’t open this image.');
  await expect(upload.error('oversize.jpg')).toHaveText('Too large. Keep it under 8 MB.');
  await expect(upload.error('portrait.png')).toHaveText(
    'Use a landscape image at least 1600 px wide.',
  );
  await expect(upload.error('square.jpg')).toHaveText(
    'Use a landscape image at least 1600 px wide.',
  );
  await expect(upload.error('poster.jpg')).toHaveText('Choose a photo up to 24 megapixels.');
  await expect(upload.add).toBeDisabled();
  await upload.cancel();
  await expect(upload.dialog).toBeHidden();
  await expect(images.addMore).toBeFocused();
  await expect(images.heading('3 images')).toBeVisible();
  expect(api.requests).not.toContain('POST /api/admin/events/seashore/images');
});

test('ignores non-file drops and clears the queue on Escape, Close and Cancel', async ({
  images,
  api,
  picture,
}) => {
  await images.visit('lanterns');
  await expect(images.empty).toBeVisible();
  const { upload } = images;
  await images.dropText();
  await expect(upload.dialog).toBeHidden();
  const file = await picture('lantern.png');
  await images.startEmptyUpload();
  await upload.choose(file);
  await expect(upload.add).toBeEnabled();
  await images.escape();
  await expect(upload.dialog).toBeHidden();
  await images.startUpload();
  await expect(upload.entries).toHaveCount(0);
  await upload.drop(file);
  await expect(upload.add).toBeEnabled();
  await upload.close();
  await expect(upload.dialog).toBeHidden();
  await expect(images.uploadButton).toBeFocused();
  await images.startUpload();
  await expect(upload.entries).toHaveCount(0);
  await upload.choose(file);
  await expect(upload.add).toBeEnabled();
  await upload.cancel();
  await expect(upload.dialog).toBeHidden();
  await images.startEmptyUpload();
  await expect(upload.entries).toHaveCount(0);
  await expect(upload.add).toBeDisabled();
  expect(api.requests).not.toContain('POST /api/admin/events/lanterns/images');
});

test('adds only valid photos, keeps file-level errors and reports the successful count on Done', async ({
  images,
  api,
  picture,
}) => {
  const { upload } = images;
  await images.visit('print');
  await images.addImages();
  const rejected = await picture('old.jpg');
  const accepted = await picture('workshop.png');
  await upload.choose([
    rejected,
    accepted,
    { name: 'notes.txt', mimeType: 'text/plain', buffer: Buffer.from('notes') },
  ]);
  await expect(upload.entries).toHaveCount(3);
  await expect(upload.add).toHaveText('Add 2 images');
  await api.failNext('events/print/images', 413);
  await upload.submit();
  await expect(upload.error(rejected.name)).toHaveText(
    'This image is too large. Choose a file up to 8 MB.',
  );
  await expect(upload.error('notes.txt')).toHaveText('Choose a JPG or PNG.');
  await expect(upload.progress(accepted.name)).toHaveAttribute('value', '100');
  await expect(upload.removeButton(accepted.name)).toBeHidden();
  await expect(upload.removeButton(rejected.name)).toBeEnabled();
  await expect(upload.add).toBeDisabled();
  await upload.done();
  await expect(upload.dialog).toBeHidden();
  await expect(images.notice).toContainText('1 image added.');
  await expect(images.photo('Children printing with paint')).toContainText('Cover');
  await expect(images.photo('Image 2 without alt text')).toBeVisible();
  expect(api.uploadedFileNames).toEqual([accepted.name]);
  await images.addImages();
  await expect(upload.entries).toHaveCount(0);
});

test('retries a rejected file without resubmitting its successful sibling', async ({
  images,
  api,
  picture,
}) => {
  const { upload } = images;
  await images.visit('lanterns');
  await images.startUpload();
  const retry = await picture('park.jpg');
  const accepted = await picture('green.png');
  await upload.choose([retry, accepted]);
  await expect(upload.add).toHaveText('Add 2 images');
  await api.failNext('events/lanterns/images', 422, 'The uploaded photo could not be processed.');
  await upload.submit();
  await expect(upload.error(retry.name)).toHaveText('The uploaded photo could not be processed.');
  await expect(upload.progress(accepted.name)).toHaveAttribute('value', '100');
  await upload.remove(retry.name);
  await expect(upload.entries).toHaveCount(1);
  await expect(upload.add).toBeDisabled();
  await upload.choose(retry);
  await expect(upload.add).toHaveText('Add 1 image');
  await upload.submit();
  await expect(upload.dialog).toBeHidden();
  await expect(images.notice).toContainText('2 images added.');
  await expect(images.photos).toHaveCount(2);
  expect(api.uploadedFileNames).toEqual([accepted.name, retry.name]);
});

test('announces each result once and retries only the rejected photo with the keyboard', async ({
  images,
  api,
  picture,
}) => {
  const { upload } = images;
  await images.visit('lanterns');
  await images.startUpload();
  const rejected = await picture('park.jpg');
  const accepted = await picture('green.png');
  await upload.choose([
    rejected,
    accepted,
    { name: 'notes.txt', mimeType: 'text/plain', buffer: Buffer.from('notes') },
  ]);
  await expect(upload.results).toHaveText(['notes.txt: Choose a JPG or PNG.']);
  await expect(upload.retryButton('notes.txt')).toHaveCount(0);
  await expect(upload.add).toHaveText('Add 2 images');
  await api.failNext('events/lanterns/images');
  await upload.submit();
  const failed = 'park.jpg: Couldn’t save your changes. Please try again.';
  await expect(upload.results).toHaveText([
    'notes.txt: Choose a JPG or PNG.',
    failed,
    'green.png added.',
  ]);
  await expect(upload.added(accepted.name)).toBeVisible();
  await expect(upload.retryButton(accepted.name)).toHaveCount(0);
  for (const width of [320, 1280]) {
    await images.fit(width);
    await expect(upload.retryButton(rejected.name)).toBeInViewport();
    await images.checkAccessibility();
  }

  await api.failNext('events/lanterns/images', 422, 'The uploaded photo could not be processed.');
  await upload.retryByKeyboard(rejected.name);
  await expect(upload.error(rejected.name)).toHaveText(
    'The uploaded photo could not be processed.',
  );
  await expect(upload.results).toHaveCount(4);
  await expect(upload.results.last()).toHaveText(
    'park.jpg: The uploaded photo could not be processed.',
  );
  await expect(upload.retryButton(rejected.name)).toBeFocused();

  await upload.retryByKeyboard(rejected.name);
  await expect(upload.added(rejected.name)).toBeVisible();
  await expect(upload.results).toHaveCount(5);
  await expect(upload.results.last()).toHaveText('park.jpg added.');
  await expect(upload.retryButton(rejected.name)).toHaveCount(0);
  await expect(upload.list).toBeFocused();
  await upload.done();
  await expect(images.notice).toContainText('2 images added.');
  await expect(images.photos).toHaveCount(2);
  expect(api.uploadedFileNames).toEqual([accepted.name, rejected.name]);
  await images.startUpload();
  await expect(upload.results).toHaveCount(0);
});

test('closes after a retry completes the batch', async ({ images, api, picture }) => {
  const { upload } = images;
  await images.visit('lanterns');
  await images.startUpload();
  const photo = await picture('park.jpg');
  await upload.choose(photo);
  await api.failNext('events/lanterns/images');
  await upload.submit();
  await expect(upload.error(photo.name)).toContainText('Couldn’t save');
  await upload.retryByKeyboard(photo.name);
  await expect(upload.dialog).toBeHidden();
  await expect(images.notice).toContainText('1 image added.');
  await expect(images.photos).toHaveCount(1);
});
