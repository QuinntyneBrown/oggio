// Acceptance Test
// Traces to: L2-265, L2-266, L2-276
// Description: Reach Import events from Sources, read the file guidance and choose a destination within the role.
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
