// Acceptance Test
// Traces to: L2-368, L2-331, L2-143, L2-144, L2-085, L2-086
// Description: An admin fills a carousel on Today from collections, in the order they choose.
import { expect, test } from '../fixtures/admin';
import { sampleCollections } from '../fixtures/admin-collections';
import { appearances, expectReflow, reflowSizes } from '../fixtures/reflow';

const choose = 'Choose 1 to 5 published or scheduled collections.';

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows.push(...sampleCollections());
});

test('the kind is offered only while Collections is on', async ({ api, shell, carousels }) => {
  await shell.open('/carousels/new');
  await expect(carousels.kinds).toHaveCount(6);
  await expect(carousels.main).toContainText('Fills itself from one or more collections');
  api.session.collections = false;
  await shell.open('/carousels/new');
  await expect(carousels.kinds).toHaveCount(5);
});

test('saves a carousel from collections in their chosen order', async ({
  api,
  shell,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await carousels.choose('From collections');
  await carousels.rename('Summer days out');
  // Nothing is chosen yet.
  await expect(carousels.preview).toContainText('Choose a collection to see the carousel.');
  await carousels.saveNew();
  await expect(carousels.summary).toBeFocused();
  await carousels.openProblem(choose);
  await expect(carousels.useBox('Summer by the Water')).toBeFocused();
  expect(api.requests).not.toContain('POST /api/admin/carousels');

  await expect(carousels.sourceRows).toContainText([
    '18 events · updates itself',
    '6 events · live from Mon 14 Jun, 07:00',
    '1 event · draft — publish it to use here',
  ]);
  await expect(carousels.useBox('Dinosaur Days')).toBeDisabled();
  await expect(carousels.sourceMoves).toHaveCount(0);

  await carousels.use('Été en famille');
  await expect(carousels.useBox('Été en famille')).toBeFocused();
  await expect(carousels.sourceLinks.first()).toHaveText('Été en famille');
  await carousels.use('Summer by the Water');
  await expect(carousels.sourceMoves).toHaveCount(4);
  await carousels.moveSource('Summer by the Water', 'up');
  await expect(carousels.sourceLinks).toHaveText([
    'Summer by the Water',
    'Été en famille',
    'Dinosaur Days',
  ]);
  await expect(carousels.button('Move down: Summer by the Water')).toBeFocused();

  await expect(carousels.option('Mix them')).toBeChecked();
  await expect(carousels.limit).toHaveValue('20');
  await carousels.choose('One after another');
  await carousels.showUpTo(8);
  await carousels.saveNew();
  await carousels.expectSavedUrl();
  await expect(shell.title).toHaveText('Summer days out');
  await expect(carousels.kinds).toHaveCount(0);
  await expect(carousels.main).toContainText('All changes saved');
  const rows = api.collections.rows;
  expect(api.drafts[0].draft).toMatchObject({
    kind: 'collections',
    collections: [rows[0].id, rows[1].id],
    combine: 'sequence',
    limit: 8,
    eventIds: [],
    topUp: null,
  });
  await expect(carousels.sourceLinks.first()).toHaveText('Summer by the Water');
  await carousels.leaveOut('Summer by the Water');
  await expect(carousels.main).toContainText('Unsaved changes');
  await expect(carousels.sourceMoves).toHaveCount(0);
});

test('shows the order families would see and where each event is from', async ({
  shell,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await carousels.choose('From collections');
  await carousels.use('Summer by the Water', 'Été en famille');
  await expect(carousels.orderRows.first()).toContainText('From Summer by the Water');
  await expect(carousels.orderRows.nth(1)).toContainText('From Été en famille');
  const count = await carousels.orderRows.count();
  await expect(carousels.order).toContainText(`${count} of 20 · from collections`);
  await expect(carousels.order).toContainText(
    'The order comes from the collections and updates as their events change.',
  );
  await expect(carousels.preview).toContainText('Sample household');
  await carousels.openSource('Summer by the Water');
  await carousels.act('Discard changes');
  await shell.expectPath('/collections/00000000-0000-4000-8000-000000000001');
});

test('five can be chosen, and one that was unpublished can still be taken out', async ({
  api,
  shell,
  carousels,
}) => {
  const [first] = api.collections.rows;
  for (let n = 4; n < 9; n++)
    api.collections.rows.push({
      ...first,
      id: `00000000-0000-4000-8000-00000000000${n}`,
      name: 'Theme ' + n,
    });
  await shell.open('/carousels/new');
  await carousels.choose('From collections');
  await carousels.rename('Every theme');
  await carousels.use('Theme 4', 'Theme 5', 'Theme 6', 'Theme 7', 'Theme 8');
  await expect(carousels.useBox('Summer by the Water')).toBeDisabled();
  await carousels.leaveOut('Theme 8');
  await expect(carousels.useBox('Summer by the Water')).toBeEnabled();
  await carousels.saveNew();
  await carousels.expectSavedUrl();
  for (const row of api.collections.rows) row.status = 'draft';
  await shell.reload();
  await expect(carousels.useBox('Theme 4')).toBeEnabled();
  await expect(carousels.useBox('Theme 8')).toBeDisabled();
  await shell.navigate('Carousels');
  await expect(carousels.rows).toContainText(['Needs a collection']);
});

test('the list says what fills it, and so does the question before it goes live', async ({
  shell,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await carousels.choose('From collections');
  await carousels.rename('Summer days out');
  await carousels.use('Summer by the Water');
  await carousels.act('Publish');
  await expect(carousels.dialog).toContainText('with events from 1 collection.');
  await carousels.confirm('Put it live');
  await expect(carousels.stage).toHaveText('Live');
  await shell.navigate('Carousels');
  await expect(carousels.firstRow).toContainText('From collections');
  await expect(carousels.firstRow).toContainText('From 1 collection');
});

test('retries the list of collections, and says when there are none', async ({
  api,
  shell,
  carousels,
}) => {
  await api.failNext('collections');
  await shell.open('/carousels/new');
  await carousels.choose('From collections');
  await expect(carousels.alert).toContainText('Couldn’t load collections');
  await carousels.act('Try again');
  await expect(carousels.sourceRows).toHaveCount(3);
  api.collections.rows.length = 0;
  await shell.reload();
  await carousels.choose('From collections');
  await expect(carousels.source).toContainText('No collections yet.');
});

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test(`from collections at ${size.name} in ${appearance.name}`, async ({ shell, carousels }) => {
      await shell.view(size, appearance);
      await shell.open('/carousels/new');
      await carousels.choose('From collections');
      await carousels.use('Summer by the Water', 'Été en famille');
      await expect(carousels.orderRows.first()).toBeVisible();
      await expectReflow(carousels, 'Source', {
        use: carousels.useBox('Summer by the Water'),
        move: carousels.sourceMoves.nth(1),
        limit: carousels.limit,
      });
      await carousels.checkAccessibility();
    });
  }
}

test('unfiltered publication explains that the limit is inactive', async ({
  api,
  shell,
  carousels,
}) => {
  api.session.unfilteredCarousels = true;
  await shell.open('/carousels/new');
  await carousels.choose('From collections');
  await carousels.rename('Summer outings');
  await carousels.use('Summer by the Water');
  await expect(carousels.main).toContainText('Visibility rules are off');
  await carousels.act('Publish');
  await expect(carousels.dialog).toContainText('All published matches');
  await expect(carousels.dialog).not.toContainText('3 events');
});
