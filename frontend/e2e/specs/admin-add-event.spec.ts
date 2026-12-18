// Acceptance Test
// Traces to: L2-369
// Description: Save and resume a manual event, fix an upload and publish with a generated cover.
import { expect, test } from '../fixtures/admin';

test('add an event with a mixed gallery and retry a failed publish', async ({
  editor,
  events,
  api,
  images,
}) => {
  api.session.imageGeneration = true;
  await editor.simulateFailures();
  await events.open();
  await editor.start();
  await editor.act('Publish');
  await expect(editor.alertMessage).toContainText('Finish these');
  await editor.enter('Title', 'Lantern parade');
  await expect(editor.duplicate).toBeVisible();
  await editor.enter('Title', 'Family music');
  await editor.complete();
  await editor.uploadPair();
  await expect(editor.alertMessage).toContainText('Choose a JPG');
  await editor.enter('Alt text', 'Band');
  await editor.act('Save draft');
  await expect(editor.savedMessage).toBeVisible();
  await events.reload();
  await expect(editor.inputNamed('Title')).toHaveValue('Family music');
  await expect(editor.inputNamed('Alt text')).toHaveValue('Band');
  await editor.act('Generate');
  await images.generate.generate();
  await editor.act('Add to event');
  await editor.lastCover();
  for (const width of [320, 768, 1280]) await events.fit(width);
  await editor.checkAccessibility();
  await editor.act('Publish');
  await expect(editor.alertMessage).toContainText('try again');
  await editor.act('Publish');
  await expect(editor.publicPage).toHaveAttribute('href', 'https://oggio.ca/e/music-example');
  await editor.act('Add another');
  await expect(editor.inputNamed('Title')).toHaveValue('');
});

test('keeps manual entry and upload available in dark mode when lookup fails and generation is off', async ({
  editor,
  events,
  api,
}) => {
  api.session.imageGeneration = false;
  await editor.view(
    { width: 320, height: 720 },
    { name: 'Auto-dark', device: 'dark', chosen: null },
  );
  await editor.simulateFailures();
  await events.open();
  await editor.start();
  await editor.enter('Title', 'Kite workshop');
  await editor.enter('Listing link (optional)', 'https://example.org/missing');
  await editor.act('Fill in');
  await expect(editor.alertMessage).toContainText('No match');
  await expect(editor.inputNamed('Title')).toHaveValue('Kite workshop');
  await expect(editor.button('Upload photos')).toBeEnabled();
  await expect(editor.button('Generate')).toHaveCount(0);
  await editor.fit(320);
  await editor.checkAccessibility();
});
