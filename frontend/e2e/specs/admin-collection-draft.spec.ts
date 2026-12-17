// Acceptance Test
// Traces to: L2-333, L2-326, L2-343
// Description: Open a saved draft as families would see it, from its editor, before anything is published.
import { expect, test } from '../fixtures/admin';
import { sampleCollections, sampleSections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

const draftId = '00000000-0000-4000-8000-000000000003';
const scheduledId = '00000000-0000-4000-8000-000000000002';

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
});

test('opens from the editor of anything that is not published (L2-326 criterion 1, L2-333 criterion 6)', async ({
  collection,
  draft,
}) => {
  await collection.openAt();
  await expect(collection.viewPage).toBeVisible();
  await expect(collection.openPreview).toBeHidden();
  await collection.openAt(scheduledId);
  await expect(collection.viewPage).toBeHidden();
  const address = `/collections/${scheduledId}/preview`;
  await expect(collection.openPreview).toHaveAttribute('href', address);
  await expect(collection.openPreview).toHaveAttribute('target', '_blank');
  await draft.openAt(scheduledId);
  await expect(draft.name).toHaveText('Été en famille');
  await draft.isCalled('Preview: Été en famille · Oggio Admin');
});

test('shows the draft as families would see it, under a banner (L2-333 criterion 6)', async ({
  draft,
}) => {
  await draft.openAt();
  await expect(draft.banner).toContainText(
    'Preview · not published · only Oggio admins can see this',
  );
  await expect(draft.name).toHaveText('Été en famille');
  await expect(draft.hero).toContainText('Collection · 6 events');
  await expect(draft.picture).toHaveAttribute('src', '/api/admin/photos/p1');
  await expect(draft.pick).toContainText('Our favourite way to start the summer.');
  await expect(draft.sections).toHaveText([
    'Toddler soft play',
    'Everything in this collection',
    'Before you go',
    'For little ones',
    'New dates every week',
  ]);
  await expect(draft.cards).toHaveCount(6);
  await expect(draft.menu).toHaveCount(0);

  // The admin host has none of the family app's pages.
  const site = 'https://oggio.ca';
  await expect(draft.getPicks).toHaveAttribute('href', site + '/');
  await expect(draft.seeEvent).toHaveAttribute('href', site + '/e/event-e0');
  await draft.pressShare();
  await expect(draft.told).toHaveText('The link works once it’s published');
  await draft.pressSignUp();
  await expect(draft.early).toHaveText('Signing up works once it’s published');

  await draft.goBack();
  await draft.isAt('/collections/' + scheduledId);
});

test('shows a draft that still lacks its hero and its words', async ({ api, draft }) => {
  api.collections.opensWithSections = [
    { ...sampleSections[1], title: '' },
    { ...sampleSections[2], heading: '' },
  ];
  await draft.openAt(draftId);
  await expect(draft.name).toHaveText('Dinosaur Days');
  await expect(draft.picture).toHaveCount(0);
  await expect(draft.sections).toHaveText(['Untitled carousel', 'Untitled text']);
  await draft.checkAccessibility();
});

test('can be tried again, and leads back when the collection is gone (L2-333 criterion 4)', async ({
  api,
  draft,
}) => {
  api.collections.refusals.push({ status: 503 });
  await draft.openAt();
  await expect(draft.name).toHaveText('Couldn’t load this collection');
  await draft.tryAgain();
  await expect(draft.name).toHaveText('Été en famille');
  api.collections.rows = [];
  await draft.openAt();
  await expect(draft.name).toHaveText('This collection doesn’t exist any more');
  await draft.isAt('/collections/' + scheduledId);
});

test('needs a signed-in admin, and collections to be on (L2-341 criterion 1)', async ({
  api,
  draft,
}) => {
  api.session.collections = false;
  await draft.openAt();
  await draft.isAt('/events');
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`fits ${width}px in ${appearance.name} (L2-343 criteria 1, 7 and 8)`, async ({
      draft,
    }) => {
      await draft.view({ width, height: 840 }, appearance);
      await draft.openAt();
      await expect(draft.cards).toHaveCount(6);
      await draft.fit(width);
      await draft.checkAccessibility();
      expect(await draft.smallTargets()).toEqual([]);
    });
  }
}
