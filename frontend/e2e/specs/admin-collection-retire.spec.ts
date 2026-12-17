// Acceptance Test
// Traces to: L2-330, L2-343
// Description: Take a collection's page down, or delete it for good, after a question that says what happens.
import { expect, test } from '../fixtures/admin';
import { sampleCollections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

const summer = '00000000-0000-4000-8000-000000000001';
const little = '00000000-0000-4000-8000-000000000002';
const dinosaurs = '00000000-0000-4000-8000-000000000003';

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
});

test('unpublishes a collection and keeps what was typed (L2-330 criterion 9)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.write('tagline', 'Beaches and boats');
  await collection.chooseMore('Unpublish');
  await expect(collection.retiring).toHaveAccessibleName('Unpublish Summer by the Water?');
  await expect(collection.retiring).toContainText(
    'Its page will say this collection isn’t available, and carousels on Today stop using it. Its 1,284 subscribers stay on the list but get nothing until you publish it again.',
  );
  await collection.checkAccessibility();
  await collection.answerRetiring('Cancel');
  await expect(collection.retiring).toBeHidden();
  await expect(collection.more).toBeFocused();

  await collection.chooseMore('Unpublish');
  const release = await api.hold('collections/*/unpublish');
  await collection.answerRetiring('Unpublish');
  await expect(collection.unpublishing).toBeDisabled();
  release();
  await expect(collection.status.filter({ hasText: /^Unpublished$/ })).toBeVisible();
  await expect(collection.retiring).toBeHidden();
  await expect(collection.title).toBeFocused();
  await expect(collection.flag).toHaveText('Draft');
  await expect(collection.tagline).toHaveValue('Beaches and boats');
  await expect(collection.foot).toContainText(
    'Unsaved changes · it stays a draft until you publish',
  );
  await expect(collection.history.first()).toContainText('unpublished it');
  expect(api.collections.unpublished).toEqual([1]);
});

test('deletes a collection and returns to the list (L2-330 criterion 10)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  // Unsaved changes go with it, so nothing asks about them.
  await collection.write('tagline', 'Beaches and boats');
  await collection.chooseMore('Delete collection');
  await expect(collection.retiring).toHaveAccessibleName('Delete Summer by the Water?');
  await expect(collection.retiring).toContainText(
    'Its page and link stop working for good, and the link is never used again. Carousels on Today stop using it, and its 1,284 subscribers are removed with their addresses. This can’t be undone.',
  );
  await collection.checkAccessibility();
  await collection.answerRetiring('Keep it');
  await expect(collection.more).toBeFocused();
  expect(api.collections.deleted).toEqual([]);

  await collection.chooseMore('Delete collection');
  await collection.answerRetiring('Delete collection');
  await collection.expectPath('/collections');
  await expect(collection.status.filter({ hasText: 'Summer by the Water deleted' })).toBeVisible();
  await expect(collection.main).not.toContainText('Beaches, splash pads');
  await expect(collection.leaving).toBeHidden();
  expect(api.collections.deleted).toEqual([{ id: summer, version: 1 }]);
});

test('More actions offers what each status allows (L2-330 criteria 7, 9 and 10)', async ({
  collection,
}) => {
  await collection.openAt(little);
  await collection.openMore();
  await expect(collection.moreItems).toHaveText(['Cancel schedule', 'Delete collection']);
  await collection.openAt(dinosaurs);
  await collection.openMore();
  await expect(collection.moreItems).toHaveText(['Delete collection']);
  await collection.pressLastMore();
  // Families never had its link, so there is less to warn about.
  await expect(collection.retiring).toContainText(
    'Its details, sections and history are removed. This can’t be undone.',
  );
  await expect(collection.retiring).not.toContainText('link');
  await collection.openAt();
  await collection.openMore();
  await expect(collection.moreItems).toHaveText(['Unpublish', 'Delete collection']);
});

test('a failure keeps the collection and can be tried again (L2-330 criterion 11)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  const at = new Date().toISOString();
  api.collections.refusals.push(
    { status: 500 },
    { status: 409, json: { actor: 'Tom Okafor', at } },
  );
  await collection.chooseMore('Delete collection');
  await collection.answerRetiring('Delete collection');
  await expect(collection.alert.filter({ hasText: 'Couldn’t save. Try again.' })).toBeVisible();
  await expect(collection.retiring).toBeHidden();
  await expect(collection.name).toHaveValue('Summer by the Water');
  await collection.act('Try again');
  await expect(collection.stale).toContainText('Tom Okafor changed this collection just now.');
  expect(api.collections.deleted).toHaveLength(2);
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`fits ${width}px in ${appearance.name} (L2-343 criteria 1, 7 and 8)`, async ({
      collection,
    }) => {
      await collection.view({ width, height: 840 }, appearance);
      await collection.openAt();
      await expect(collection.more).toBeVisible();
      expect(await collection.menuFits()).toBe(true);
      await collection.pressLastMore();
      await expect(collection.retiring).toBeVisible();
      await collection.fit(width);
      await collection.checkAccessibility();
      expect(await collection.smallTargets()).toEqual([]);
    });
  }
}
