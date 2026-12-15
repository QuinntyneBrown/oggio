// Acceptance Test
// Traces to: L2-080, L2-085, L2-086
// Description: Admin image galleries, details, uploads, deletion and Undo stay usable and accessible at 320 px and 200% zoom in each theme.
import { expect, test } from '../fixtures/admin-images';
import { appearances, expectReadable, expectReflow, reflowSizes } from '../fixtures/reflow';

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ images }) => images.view(size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      test('empty gallery and the upload dialog with its progress and a failed batch', async ({
        images,
        api,
        picture,
      }) => {
        const { upload } = images;
        await images.visit('lanterns');
        await expect(images.empty).toBeVisible();
        expect(await images.colourScheme()).toBe(theme);
        await expectReflow(images, 'Empty gallery', {
          'Upload images': images.emptyUpload,
        });
        expect(await images.accessibilityIssues()).toEqual([]);

        await images.startEmptyUpload();
        await expect(upload.dialog).toBeVisible();
        const long = 'a-very-long-photo-name-from-the-lantern-parade-evening-walk.jpg';
        const kept = await picture(long);
        const rejected = await picture('park.jpg');
        await upload.choose([
          kept,
          rejected,
          { name: 'notes.txt', mimeType: 'text/plain', buffer: Buffer.from('notes') },
        ]);
        await expect(upload.error('notes.txt')).toBeVisible();
        await expectReflow(images, 'Upload with file feedback', {
          Cancel: upload.cancelButton,
          'Remove file': upload.removeButton('notes.txt'),
          'Add images': upload.add,
        });
        expect(await images.accessibilityIssues()).toEqual([]);

        const release = await api.hold('events/lanterns/images');
        try {
          await upload.submit();
          await expect(upload.progress(long)).toBeVisible();
          await expectReflow(images, 'Upload progress', {});
          await expectReadable(upload.progress(long), 'Upload progress bar');
          expect(await images.accessibilityIssues()).toEqual([]);
        } finally {
          release();
        }
        await expect(upload.progress(long)).toHaveAttribute('value', '100');
      });

      test('a failed batch keeps its feedback and retry in view', async ({
        images,
        api,
        picture,
      }) => {
        const { upload } = images;
        await images.visit('lanterns');
        await images.startEmptyUpload();
        const bad = await picture('a-very-long-photo-name-that-fails-to-upload-at-all.jpg');
        const good = await picture('green.png');
        await upload.choose([bad, good]);
        await api.failNext('events/lanterns/images', 413);
        await upload.submit();
        await expect(upload.error(bad.name)).toContainText('too large');
        await expectReflow(images, 'Failed batch', {
          'Remove file': upload.removeButton(bad.name),
          Done: upload.doneButton,
        });
        expect(await images.accessibilityIssues()).toEqual([]);
      });

      test('populated gallery, details with crops and alt text, deletion and Undo', async ({
        images,
      }) => {
        await images.visit('seashore');
        await expect(images.heading('3 images')).toBeVisible();
        expect(await images.colourScheme()).toBe(theme);
        await expectReflow(images, 'Gallery', {
          'Add more': images.addMore,
          'Image with alt text': images.photo('Family at the rock pools'),
        });
        await expectReadable(images.warning, 'Gallery: missing alt text warning');
        expect(await images.accessibilityIssues()).toEqual([]);

        await images.choose('Child holding a crab');
        await expect(images.detailsHeading).toBeVisible();
        await images.showAlt();
        await expectReflow(images, 'Details', {
          'Alt text': images.alt,
          'Make cover': images.setCover,
        });
        await expectReadable(images.phoneCrop, 'Details: phone crop');
        await expectReadable(images.wideCrop, 'Details: wide crop');
        expect(await images.accessibilityIssues()).toEqual([]);

        await images.editAlt('x'.repeat(140));
        await images.showAlt();
        await expectReflow(images, 'Long alt text', { 'Save alt text': images.save });
        expect(await images.accessibilityIssues()).toEqual([]);

        await images.requestDeletion();
        await expect(images.confirmation).toBeVisible();
        await expectReflow(images, 'Delete confirmation', {
          'Delete image': images.confirmDelete,
          'Keep it': images.keep,
        });
        expect(await images.accessibilityIssues()).toEqual([]);
        await images.deleteImage();
        await expect(images.photo('Child holding a crab')).toHaveCount(0);
        await expectReflow(images, 'Undo', { Undo: images.undo });
        expect(await images.accessibilityIssues()).toEqual([]);
      });
    });
  }
}
