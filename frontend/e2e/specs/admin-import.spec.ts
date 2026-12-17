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

test('a file that cannot be right is refused before anything is sent', async ({ imports, api }) => {
  await imports.open('/jobs/import');
  await imports.choose('events.csv', 10);
  await expect(imports.problem).toContainText('events.csv isn’t a .json file.');
  await expect(imports.problem).toBeFocused();
  await imports.choose('big.json', 10 * 1024 * 1024 + 1);
  await expect(imports.problem).toContainText('big.json is over the 10 MB limit.');
  await imports.drop('one.json', 'two.json');
  await expect(imports.problem).toContainText('Choose one file at a time.');
  await imports.checkAccessibility();
  expect(api.requests.filter((request) => /^(POST|PUT) .*imports/.test(request))).toEqual([]);
  expect(api.imports.length).toBe(0);
});

test('a file travels in parts and reports its rows or its problem', async ({ imports, api }) => {
  await imports.open('/jobs/import');
  await imports.choose('big.json', 40 * 1024);
  await expect(imports.found).toHaveText('3 events found');
  expect(api.imports.received).toBe(40 * 1024);
  await expect(imports.drafts).toBeDisabled();

  api.imports.rejection = 'The file isn’t valid JSON. Check line 2, column 1.';
  await imports.chooseAnother();
  await imports.drop('broken.json');
  await expect(imports.problem).toContainText('broken.json: The file isn’t valid JSON.');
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
