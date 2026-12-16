// Acceptance Test
// Traces to: L2-143, L2-148, L2-149
// Description: Pick from suggested events, review or automate top-ups, and keep working when the model cannot help.
import { expect, test } from '../fixtures/admin';
import { appearances, reflowSizes } from '../fixtures/reflow';

const sea = ['seashore', 'print', 'farm'];

test('suggests events above the full list without ticking them', async ({
  api,
  shell,
  carousels,
}) => {
  api.matches = ['lanterns'];
  const saved = api.carousel('By the sea', sea);
  await shell.open('/carousels/' + saved.id);
  await carousels.openPicker();
  await expect(carousels.suggested).toContainText('Suggested for “By the sea”');
  await expect(carousels.suggestedOptions).toHaveCount(1);
  await expect(carousels.suggestedOptions).not.toBeChecked();
  await expect(carousels.suggested).toContainText('fits.');
  await expect(carousels.picker).toContainText('All upcoming events');
  expect(api.matchRequests.at(-1)).toEqual({ title: 'By the sea', note: '', exclude: sea });
  await carousels.checkAccessibility();
});

test('keeps the list and search when suggestions fail, and tries again', async ({
  api,
  shell,
  carousels,
}) => {
  const saved = api.carousel('By the sea', sea);
  await shell.open('/carousels/' + saved.id);
  await carousels.openPicker();
  await expect(carousels.picker).toContainText(
    'Couldn’t get suggestions. You can still pick events below.',
  );
  await expect(carousels.options.first()).toBeVisible();
  api.matches = ['lanterns'];
  await carousels.askAgain();
  await expect(carousels.suggestedOptions).toHaveCount(1);
});

test('fills a new titled carousel with unsaved suggestions marked by AI', async ({
  api,
  shell,
  carousels,
}) => {
  api.matches = sea;
  await shell.open('/carousels/new');
  await expect(carousels.fill).toHaveCount(0);
  await carousels.rename('By the sea');
  await carousels.fillWithSuggestions();
  await expect(carousels.picks).toHaveCount(3);
  await expect(carousels.picks.first()).toContainText('Suggested by AI');
  expect(api.drafts).toHaveLength(0);
  await carousels.saveNew();
  await carousels.expectSavedUrl();
  await expect(carousels.picks).toHaveCount(3);
  await expect(carousels.picks.first()).not.toContainText('Suggested by AI');
});

test('adds or skips waiting events and counts them on the list', async ({
  api,
  shell,
  carousels,
}) => {
  const saved = api.carousel('By the sea', sea, {
    waiting: [api.match('lanterns')],
  });
  await shell.open('/carousels');
  await expect(carousels.row('By the sea')).toContainText('1 to review');
  await carousels.edit('By the sea');
  await expect(carousels.topUp('Suggest events for me to approve')).toBeChecked();
  await expect(carousels.topUps).toContainText('1 new event could fit');
  await carousels.addSuggested(api.match('lanterns').event.title);
  await expect(carousels.picks).toHaveCount(4);
  await expect(carousels.topUps).toHaveCount(0);
  await carousels.save();
  await expect.poll(() => saved.waiting.length).toBe(0);
});

test('skips a waiting event and keeps unsaved edits', async ({ api, shell, carousels }) => {
  const saved = api.carousel('By the sea', sea, { waiting: [api.match('lanterns')] });
  await shell.open('/carousels/' + saved.id);
  await carousels.rename('By the water');
  await carousels.skipSuggested(api.match('lanterns').event.title);
  await expect(carousels.topUps).toHaveCount(0);
  await expect(carousels.name).toHaveValue('By the water');
  expect(saved.waiting).toHaveLength(0);
});

test('adds every waiting event at once', async ({ api, shell, carousels }) => {
  const saved = api.carousel('By the sea', ['seashore', 'print'], {
    waiting: [api.match('farm'), api.match('lanterns')],
  });
  await shell.open('/carousels/' + saved.id);
  await carousels.addAll();
  await expect(carousels.picks).toHaveCount(4);
});

test('warns before automatic top-ups and marks what the AI added', async ({
  api,
  shell,
  carousels,
}) => {
  const saved = api.carousel('By the sea', sea, { addedByAi: { farm: 'Feeding time fits.' } });
  const warning = 'Events the AI adds will show to families without a review.';
  await shell.open('/carousels/' + saved.id);
  await expect(carousels.pickRow('Feeding time')).toContainText('Added by AI');
  await expect(carousels.pickRow('Feeding time')).toContainText('Feeding time fits.');
  await expect(carousels.text(warning)).toHaveCount(0);
  await carousels.chooseTopUp('Add matching events automatically');
  await expect(carousels.text(warning)).toBeVisible();
  await carousels.save();
  await expect.poll(() => saved.draft.topUp).toBe('automatic');
});

test('says suggestions are unavailable when the model is off', async ({
  api,
  shell,
  carousels,
}) => {
  api.aiAvailable = false;
  await shell.open('/carousels/new');
  await carousels.rename('By the sea');
  await expect(
    carousels.text('Suggestions aren’t available right now. Everything else works.'),
  ).toBeVisible();
  await expect(carousels.fill).toHaveCount(0);
});

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test(`top-ups at ${size.name} in ${appearance.name}`, async ({ api, shell, carousels }) => {
      const saved = api.carousel('By the sea', sea, {
        waiting: [api.match('lanterns')],
        addedByAi: { farm: 'Feeding time fits.' },
      });
      await shell.view(size, appearance);
      await shell.open('/carousels/' + saved.id);
      await expect(carousels.topUps).toBeVisible();
      // The preview is a strip that scrolls by itself, so only the page's own width is checked here.
      expect(await carousels.sidewaysScroll()).toBe(0);
      await carousels.checkAccessibility();
    });
  }
}
