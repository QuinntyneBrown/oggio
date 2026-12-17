// Acceptance Test
// Traces to: L2-265, L2-274, L2-276
// Description: Find an earlier upload by file, uploader and status, six to a page.
import { test, expect } from '../fixtures/admin-import';
import type { PastUpload } from '../fixtures/admin-api';
import { appearances } from '../fixtures/reflow';

const past = (
  fileName: string,
  at: string,
  by: string | null = 'Priya Shah',
  more: Partial<PastUpload> = {},
): PastUpload => ({
  id: fileName,
  fileName,
  length: 31 * 1024,
  by,
  at,
  status: 'Checked',
  rows: 12,
  ...more,
});
const history = [
  past('brighton-festival.json', '2026-06-13T07:52:00Z'),
  past('hove-library.json', '2026-06-13T06:30:00Z', 'Tom Okafor', { status: 'Uploading', rows: null }),
  past('lewes-council.json', '2026-06-12T15:20:00Z', 'Tom Okafor', { rows: 1 }),
  past('summer.xlsx', '2026-06-11T10:15:00Z', null, { rows: null }),
  past('parks-export.json', '2026-06-06T09:04:00Z', 'Tom Okafor', { status: 'Cancelled', rows: null }),
  past('worthing-pier.json', '2026-06-05T13:31:00Z'),
  past('brighton-dome.json', '2026-06-04T08:15:00Z'),
];

test('find an earlier upload', async ({ imports, api }) => {
  api.imports.history = history;
  await imports.open('/jobs/import');
  await expect(imports.uploads).toHaveCount(6);
  await expect(imports.range).toHaveText('1–6 of 7');
  await expect(imports.upload('brighton-festival.json')).toContainText(/31 KB.*Priya Shah.*Accepted.*12/s);
  await expect(imports.upload('hove-library.json')).toContainText('Unfinished');
  await expect(imports.upload('summer.xlsx')).toContainText('No events could be read');
  await expect(imports.upload('summer.xlsx')).toContainText('Former admin');
  await expect(imports.upload('parks-export.json')).toContainText('Cancelled');

  await expect(imports.earlier).toBeDisabled();
  await imports.turn('Next');
  await expect(imports.range).toHaveText('7–7 of 7');
  await expect(imports.later).toBeDisabled();
  await expect(imports.upload('brighton-dome.json')).toBeVisible();

  // A search or a status starts again from the first page.
  await imports.find('tom');
  await expect(imports.range).toHaveText('1–3 of 3');
  await imports.narrow('accepted');
  await expect(imports.uploads).toHaveCount(1);
  await expect(imports.upload('lewes-council.json')).toBeVisible();
  await imports.find('aquarium');
  await expect(imports.history).toContainText('No uploads match.');
  await imports.clearFilters();
  await expect(imports.words).toHaveValue('');
  await expect(imports.words).toBeFocused();
  await expect(imports.range).toHaveText('1–6 of 7');
});

test('the history says when it is empty, and adds an upload once it is done', async ({
  imports,
  api,
}) => {
  await imports.open('/jobs/import');
  await expect(imports.history).toContainText('No uploads yet.');
  await expect(imports.words).toHaveCount(0);
  api.imports.history = [past('events.json', '2026-06-13T07:59:00Z')];
  await imports.choose('events.json', '[{}]');
  await expect(imports.found).toBeVisible();
  await expect(imports.upload('events.json')).toBeVisible();
});

test('a file can still be sent when the history fails', async ({ imports, api }) => {
  api.imports.history = history;
  api.imports.broken = true;
  await imports.open('/jobs/import');
  await expect(imports.history).toContainText('Couldn’t load the upload history.');
  await expect(imports.zone).toBeVisible();
  api.imports.broken = false;
  await imports.reloadHistory();
  await expect(imports.uploads).toHaveCount(6);
});

for (const appearance of appearances) {
  test(`the history fits every width in ${appearance.name}`, async ({ imports, api }) => {
    api.imports.history = [
      past('brighton-and-hove-summer-programme-for-children-and-families-2026-final.json', history[0].at),
      ...history,
    ];
    await imports.view({ width: 1280, height: 900 }, appearance);
    await imports.open('/jobs/import');
    await expect(imports.uploads).toHaveCount(6);
    await expect(imports.columns).toBeVisible();
    for (const width of [320, 390, 768]) {
      await imports.fit(width);
      await expect(imports.columns).toBeHidden();
    }
    await imports.checkAccessibility();
  });
}
