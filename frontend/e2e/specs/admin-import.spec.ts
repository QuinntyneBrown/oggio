// Acceptance Test
// Traces to: L2-265, L2-266, L2-267, L2-268, L2-276
// Description: Reach Import events from Sources, choose a destination within the role, then upload, cancel and retry a file.
import { test, expect } from '../fixtures/admin-import';

test('an owner opens the page from Sources and reads the file format', async ({ imports }) => {
  await imports.open('/jobs');
  await imports.openFromSources();
  await imports.expectPath('/jobs/import');
  await expect(imports.title).toHaveText('Import events');
  await expect(imports.drafts).toBeChecked();
  await imports.chooseLive();
  await expect(imports.live).toBeChecked();
  expect(await imports.downloadTemplate()).toBe('oggio-events-template.json');

  await imports.openFormatByKeyboard();
  await expect(imports.dialog).toContainText('Up to 120 characters.');
  await imports.closeFormat();
  await expect(imports.formatButton).toBeFocused();

  for (const width of [360, 768, 1280]) await imports.fit(width);
  await imports.checkAccessibility();
  await imports.goBack();
  await imports.expectPath('/jobs');
});

test('an editor can import drafts only', async ({ imports, api }) => {
  api.session.me = api.members[1];
  await imports.open('/jobs/import');
  await expect(imports.drafts).toBeChecked();
  await expect(imports.live).toBeDisabled();
});

test('a signed-out visitor sees no import page', async ({ imports, api }) => {
  api.session.me = null;
  await imports.open('/jobs/import');
  await imports.expectPath('/sign-in');
  expect(api.requests.filter((request) => request.includes('/imports'))).toEqual([]);
});

test('no file is turned away, and several go one after another', async ({ imports, api }) => {
  await imports.open('/jobs/import');
  api.imports.rows = null;
  api.imports.note = 'It’s kept, but no events could be read from it.';
  await imports.choose('notes.csv', 10);
  await expect(imports.found).toHaveText('File accepted');
  await expect(imports.result('notes.csv')).toContainText('no events could be read');
  await imports.chooseAnother();
  await imports.drop('one.json', 'two.json');
  await expect(imports.found).toHaveText('2 files accepted');
  await imports.checkAccessibility();
});

test('a large file travels in parts and reports its events', async ({ imports, api }) => {
  await imports.open('/jobs/import');
  await imports.choose('big.json', 40 * 1024);
  await expect(imports.result('big.json')).toContainText('3 events found');
  expect(api.imports.received).toBe(40 * 1024);
  await expect(imports.drafts).toBeDisabled();
});

test('cancelling stops the upload and allows another', async ({ imports, api }) => {
  await imports.open('/jobs/import');
  const release = await imports.holdNextPart();
  await imports.choose('events.json', 40 * 1024);
  await expect(imports.progress).toBeVisible();
  for (const width of [360, 768, 1280]) await imports.fit(width);
  await imports.checkAccessibility();
  await imports.cancel();
  await expect(imports.cancelled).toBeVisible();
  await expect.poll(() => api.imports.cancelled).toBe(1);
  release();
  await imports.choose('events.json', '[{}]');
  await expect(imports.found).toBeVisible();
});

test('a dropped connection keeps the file and waits for Retry', async ({ imports, api }) => {
  await imports.open('/jobs/import');
  await imports.dropNextPart();
  await imports.choose('events.json', '[{}]');
  await expect(imports.problem).toContainText('events.json wasn’t fully uploaded.');
  await imports.retry();
  await expect(imports.found).toBeVisible();
  expect(api.imports.received).toBe(4);
});
