// Acceptance Test
// Traces to: L2-144, L2-146
// Description: Publish, pause, reorder, delete and restore carousels from the list and the editor.
import { expect, test } from '../fixtures/admin';
import type { AdminCarouselsPage } from '../pages/admin-carousels';
import type { AdminShell } from '../pages/admin-shell';

async function drafts(shell: AdminShell, carousels: AdminCarouselsPage, ...titles: string[]) {
  for (const title of titles) {
    await shell.open('/carousels/new');
    await carousels.rename(title);
    await carousels.saveNew();
    await carousels.expectSavedUrl();
  }
  await shell.open('/carousels');
}

test('publishes after naming the row, then pauses it with Undo', async ({ shell, carousels }) => {
  await drafts(shell, carousels, 'Park days', 'Rainy days');
  await carousels.pick('Rainy days', 'Publish');
  await expect(carousels.dialog).toContainText('Put “Rainy days” live?');
  await expect(carousels.dialog).toContainText('position 2 of 2, with 0 hand-picked events');
  await expect(carousels.dialog).toContainText(
    'Families see it when at least 3 events qualify for their household.',
  );
  await carousels.confirm('Cancel');
  await expect(carousels.rows.nth(1)).toContainText('Draft');
  await carousels.pick('Rainy days', 'Publish');
  await carousels.confirm('Put it live');
  await expect(
    carousels.toast(
      'Rainy days is live. Families see it when at least 3 events qualify for their household.',
    ),
  ).toBeVisible();
  await expect(carousels.rows.nth(1)).toContainText('Live');
  await carousels.pick('Rainy days', 'Pause');
  await expect(carousels.toast('Rainy days is paused.')).toBeVisible();
  await expect(carousels.rows.nth(1)).toContainText('Paused');
  await carousels.undo();
  await expect(carousels.rows.nth(1)).toContainText('Live');
});

test('moves a row by menu or by drag, saying where it went', async ({ shell, carousels }) => {
  await drafts(shell, carousels, 'First', 'Second', 'Third');
  await expect(await carousels.rowOptions('First')).toHaveText([
    'Edit',
    'Move down',
    'Publish',
    'Delete',
  ]);
  await carousels.escape();
  await carousels.pick('Third', 'Move up');
  await expect(carousels.titles).toHaveText(['First', 'Third', 'Second']);
  await expect(carousels.toast('Third, now 2 of 3')).toBeVisible();
  await expect(carousels.menu('Third')).toBeFocused();
  await carousels.drag('First', 'Second');
  await expect(carousels.titles).toHaveText(['Third', 'Second', 'First']);
  await expect(carousels.toast('First, now 3 of 3')).toBeVisible();
  await shell.reload();
  await expect(carousels.titles).toHaveText(['Third', 'Second', 'First']);
});

test('deletes with a plain warning and restores with Undo', async ({ shell, carousels }) => {
  await drafts(shell, carousels, 'Park days', 'Rainy days');
  await carousels.pick('Park days', 'Delete');
  await expect(carousels.dialog).toContainText(
    'Park days comes off Today. The events themselves stay.',
  );
  await carousels.confirm('Delete carousel');
  await expect(carousels.titles).toHaveText(['Rainy days']);
  await expect(carousels.toast('Carousel deleted.')).toBeVisible();
  await carousels.undo();
  await expect(carousels.titles).toHaveText(['Park days', 'Rainy days']);
});

test('says when a late Undo can no longer restore', async ({ api, shell, carousels }) => {
  await drafts(shell, carousels, 'Park days');
  const gone = 'This carousel can no longer be restored.';
  await api.failNext('carousels/*/restore', 410, gone);
  await carousels.pick('Park days', 'Delete');
  await carousels.confirm('Delete carousel');
  await carousels.undo();
  await expect(carousels.toast(gone)).toBeVisible();
  await expect(carousels.heading('No carousels yet')).toBeVisible();
});

test('shows what the server holds when a list action fails or is stale', async ({
  api,
  shell,
  carousels,
}) => {
  await drafts(shell, carousels, 'Park days', 'Rainy days');
  const id = api.drafts[0].id;
  await api.failNext('carousels/' + id + '/publish', 503);
  await carousels.pick('Park days', 'Publish');
  await carousels.confirm('Put it live');
  await expect(carousels.dialog).toContainText('Couldn’t publish. Nothing changed.');
  await carousels.confirm('Retry');
  await expect(carousels.rows.first()).toContainText('Live');
  const changed = 'Tom Okafor changed this carousel 2 minutes ago.';
  await api.failNext('carousels/order', 409, changed);
  await carousels.pick('Rainy days', 'Move up');
  await expect(carousels.toast(changed)).toBeVisible();
  await expect(carousels.titles).toHaveText(['Park days', 'Rainy days']);
  await carousels.act('Retry');
  await expect(carousels.titles).toHaveText(['Rainy days', 'Park days']);
});

test('publishes, pauses and deletes from the editor', async ({ shell, carousels }) => {
  await shell.open('/carousels/new');
  await carousels.act('Publish');
  await expect(carousels.summary).toBeFocused();
  await carousels.rename('Park days');
  await carousels.act('Publish');
  await expect(carousels.dialog).toContainText('position 1 of 1');
  await carousels.confirm('Put it live');
  await carousels.expectSavedUrl();
  await expect(
    carousels.toast(
      'Park days is live. Families see it when at least 3 events qualify for their household.',
    ),
  ).toBeVisible();
  await expect(carousels.stage).toHaveText('Live');
  await carousels.act('Pause');
  await expect(carousels.stage).toHaveText('Paused');
  await carousels.act('Delete');
  await carousels.confirm('Delete carousel');
  await shell.expectPath('/carousels');
  await expect(carousels.heading('No carousels yet')).toBeVisible();
  await carousels.undo();
  await expect(carousels.titles).toHaveText(['Park days']);
});

test('keeps the draft and says why when publishing a new carousel fails', async ({
  api,
  shell,
  carousels,
}) => {
  const full = '20 carousels are live. Pause one first.';
  await shell.open('/carousels/new');
  await carousels.rename('Park days');
  await carousels.act('Publish');
  await api.failNext('carousels/*/publish', 409, full);
  await carousels.confirm('Put it live');
  await carousels.expectSavedUrl();
  await expect(carousels.toast('Draft saved. ' + full)).toBeVisible();
  await expect(carousels.stage).toHaveText('Draft');
});

test('the confirmations are accessible', async ({ shell, carousels }) => {
  await drafts(shell, carousels, 'Park days');
  for (const action of ['Publish', 'Delete']) {
    await carousels.pick('Park days', action);
    await carousels.checkAccessibility();
    await carousels.escape();
    await expect(carousels.dialog).toBeHidden();
    await expect(carousels.menu('Park days')).toBeFocused();
  }
});
