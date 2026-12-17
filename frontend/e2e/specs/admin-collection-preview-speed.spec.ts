// Acceptance Test
// Traces to: L2-342
// Description: With 12 sections and 200 events the preview follows a change at once. OGGIO_PERF=1 holds it to 100 ms.
import { expect, test } from '../fixtures/admin';
import { largeCollection, sampleCollections } from '../fixtures/admin-collections';

const gate = process.env['OGGIO_PERF'] === '1';

test('follows an edit of a collection with 12 sections and 200 events (L2-342 criterion 5)', async ({
  api,
  collection,
}) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
  largeCollection(api.collections);
  await collection.openAt();
  await expect(collection.previewBlocks).toHaveCount(12);

  const elapsed = await collection.timeToPreview('Zebra days');
  test.info().annotations.push({ type: 'preview', description: `${elapsed.toFixed(0)} ms` });
  console.log(`Preview followed in ${elapsed.toFixed(1)} ms`);
  if (gate) expect(elapsed).toBeLessThanOrEqual(100);
});
