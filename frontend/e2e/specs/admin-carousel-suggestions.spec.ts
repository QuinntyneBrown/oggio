// Acceptance Test
// Traces to: L2-147
// Description: Review, edit, publish and dismiss AI carousel suggestions, ask for more, and keep working when the model is unavailable.
import { expect, test } from '../fixtures/admin';
import { appearances, expectReflow, reflowSizes } from '../fixtures/reflow';

const sea = ['seashore', 'print', 'farm'];

test.beforeEach(({ api }) => {
  api.suggestions.push(
    api.suggestion('By the sea', sea, 'Sand, shingle and salt air', 'wide'),
    api.suggestion('Animals up close', ['farm', 'seashore', 'lanterns']),
  );
});

test('lists each suggestion as a draft marked Suggested by AI', async ({ shell, carousels }) => {
  await shell.open('/carousels');
  await expect(carousels.waiting).toContainText('2 suggestions from AI are waiting.');
  await carousels.reviewWaiting();
  await expect(carousels.tab('Suggested')).toHaveAttribute('aria-selected', 'true');
  await expect(carousels.suggestions).toHaveCount(2);
  const card = carousels.suggestionCard('By the sea');
  await expect(card).toContainText('Suggested by AI');
  await expect(card).toContainText('3 events · Wide · “Sand, shingle and salt air”');
  await expect(card).toContainText('3 events share this theme over the next two weekends.');
  await expect(carousels.suggestionCard('Animals up close')).toContainText('3 events · Standard');
  await expect(carousels.main).toContainText(
    'AI reads public event details only. A suggestion is a draft: it reaches families when you publish it. Unused suggestions are cleared after 7 days.',
  );
  // A suggestion is not a carousel row yet.
  await carousels.filter('All');
  await expect(carousels.text('No carousels yet')).toBeVisible();
  await carousels.checkAccessibility();
});

test('review fills the editor, and saving keeps the AI mark in History', async ({
  shell,
  carousels,
}) => {
  await shell.open('/carousels');
  await carousels.filter('Suggested');
  await carousels.review('By the sea');
  await expect(shell.title).toHaveText('By the sea');
  await expect(carousels.stage).toHaveText('Suggested by AI');
  await expect(carousels.why).toHaveText(
    'Why AI suggests this: 3 events share this theme over the next two weekends. Change anything. It reaches families only when you publish.',
  );
  await expect(carousels.name).toHaveValue('By the sea');
  await expect(carousels.note).toHaveValue('Sand, shingle and salt air');
  await expect(carousels.option('Wide')).toBeChecked();
  await expect(carousels.selectedTitles).toHaveText([
    'Seashore safari',
    'Family print workshop',
    'Feeding time',
  ]);
  await expect(carousels.reason('Family print workshop')).toHaveText('Family print workshop fits.');
  // The kind is settled: a suggestion is hand-picked.
  await expect(carousels.option('Automatic')).toHaveCount(0);
  await carousels.checkAccessibility();

  await carousels.rename('Beside the sea');
  await carousels.saveNew();
  await carousels.expectSavedUrl();
  await expect(shell.title).toHaveText('Beside the sea');
  await expect(carousels.stage).toHaveText('Draft');
  await expect(carousels.history).toContainText(['Priya Shah started it from an AI suggestion']);
  await shell.navigate('Carousels');
  await expect(carousels.titles).toHaveText(['Beside the sea']);
  await expect(carousels.firstRow).toContainText('Draft');
  await carousels.filter('Suggested');
  await expect(carousels.suggestions).toHaveCount(1);
});

test('an untouched suggestion can be left, and only Publish puts it live', async ({
  shell,
  carousels,
}) => {
  await shell.open('/carousels');
  await carousels.filter('Suggested');
  await carousels.review('By the sea');
  await expect(carousels.name).toHaveValue('By the sea');
  await carousels.back();
  await shell.expectPath('/carousels');
  await carousels.filter('Suggested');
  await expect(carousels.suggestions).toHaveCount(2);

  await carousels.review('By the sea');
  await carousels.act('Publish');
  await expect(carousels.dialog).toContainText('Put “By the sea” live?');
  await carousels.confirm('Put it live');
  await carousels.expectSavedUrl();
  await expect(
    carousels.toast(
      'By the sea is live. Families see it when at least 3 events qualify for their household.',
    ),
  ).toBeVisible();
  await expect(carousels.stage).toHaveText('Live');
});

test('dismiss removes a suggestion at once and Undo brings it back', async ({
  shell,
  carousels,
}) => {
  await shell.open('/carousels');
  await carousels.filter('Suggested');
  await carousels.dismiss('By the sea');
  await expect(carousels.dialog).toHaveCount(0);
  await expect(carousels.toast('Suggestion dismissed.')).toBeVisible();
  await expect(carousels.suggestions).toHaveCount(1);
  await carousels.undo();
  await expect(carousels.suggestions).toHaveCount(2);
  await expect(carousels.firstSuggestion).toContainText('By the sea');
});

test('Suggest carousels shows progress, announces the count and rests for a minute', async ({
  api,
  shell,
  carousels,
}) => {
  api.proposals.push([api.suggestion('Rainy day rescue', ['print', 'lanterns', 'farm'])]);
  await carousels.holdClock();
  await shell.open('/carousels');
  // The page has read the waiting suggestions before the request to the model is held.
  await expect(carousels.waiting).toBeVisible();
  const release = await api.hold('carousels/suggestions');
  await carousels.ask();
  await expect(carousels.reading).toBeDisabled();
  await expect(carousels.reading).toHaveAttribute('aria-busy', 'true');
  await expect(carousels.statuses).toContainText(['Reading 9 upcoming events…']);
  // The page stays usable while the model reads.
  await carousels.filter('Suggested');
  await expect(carousels.suggestions).toHaveCount(2);
  release();
  await expect(carousels.toast('1 new suggestion.')).toBeVisible();
  await expect(carousels.suggestions).toHaveCount(3);
  await expect(carousels.suggest).toBeDisabled();
  await carousels.pass(61_000);
  await expect(carousels.suggest).toBeEnabled();
  await carousels.ask();
  await expect(carousels.toast('Nothing new to suggest.')).toBeVisible();
});

test('two new suggestions are announced in the plural', async ({ api, shell, carousels }) => {
  api.proposals.push([
    api.suggestion('Rainy day rescue', ['print', 'lanterns', 'farm']),
    api.suggestion('Out after dark', ['lanterns', 'seashore', 'print']),
  ]);
  await shell.open('/carousels');
  await carousels.ask();
  await expect(carousels.toast('2 new suggestions.')).toBeVisible();
});

for (const status of [503, 504, 429]) {
  test(`a model answering ${status} leaves carousels and suggestions as they were`, async ({
    api,
    shell,
    carousels,
  }) => {
    await shell.open('/carousels/new');
    await carousels.rename('Park days');
    await carousels.saveNew();
    await carousels.expectSavedUrl();
    await shell.navigate('Carousels');
    await expect(carousels.waiting).toBeVisible();
    await api.failNext('carousels/suggestions', status);
    await carousels.ask();
    await expect(carousels.unavailable).toBeVisible();
    await expect(carousels.titles).toHaveText(['Park days']);
    await expect(carousels.alerts).toHaveCount(0);
    // Everything else works.
    await carousels.pick('Park days', 'Publish');
    await carousels.confirm('Put it live');
    await expect(carousels.firstRow).toContainText('Live');
    await carousels.filter('Suggested');
    await expect(carousels.suggestions).toHaveCount(2);
    await carousels.checkAccessibility();
  });
}

test('a model switched off says so and leaves manual work open', async ({
  api,
  shell,
  carousels,
}) => {
  api.aiAvailable = false;
  await shell.open('/carousels');
  await expect(carousels.unavailable).toBeVisible();
  await expect(carousels.suggest).toBeDisabled();
  await expect(carousels.create).toBeVisible();
});

test('a failed read of suggestions does not block the carousels', async ({
  api,
  shell,
  carousels,
}) => {
  await api.failNext('carousels/suggestions');
  await shell.open('/carousels/new');
  await carousels.rename('Park days');
  await carousels.saveNew();
  await carousels.expectSavedUrl();
  await shell.navigate('Carousels');
  await expect(carousels.titles).toHaveText(['Park days']);
});

test('with none waiting, Suggested says when AI looks again and offers to ask', async ({
  api,
  shell,
  carousels,
}) => {
  api.suggestions.length = 0;
  await shell.open('/carousels');
  await expect(carousels.waiting).toHaveCount(0);
  await carousels.filter('Suggested');
  await expect(carousels.heading('No suggestions right now')).toBeVisible();
  await expect(carousels.main).toContainText(
    'AI looks again tonight, after the day’s events are scored. You can also ask now.',
  );
  await expect(carousels.suggestOffers).toHaveCount(2);
  await carousels.checkAccessibility();
});

test('review and dismiss work from the keyboard', async ({ shell, carousels }) => {
  await shell.open('/carousels');
  await carousels.filter('Suggested');
  await carousels.focusReview('By the sea');
  await carousels.tabOn();
  await expect(carousels.button('Dismiss By the sea')).toBeFocused();
  await carousels.enter();
  await expect(carousels.toast('Suggestion dismissed.')).toBeVisible();
  await carousels.focusReview('Animals up close');
  await carousels.enter();
  await expect(shell.title).toHaveText('Animals up close');
});

test('a suggestion that is no longer waiting says so', async ({ shell, carousels }) => {
  await shell.open('/carousels/new?suggestion=00000000-0000-4000-8000-000000000000');
  await expect(shell.title).toHaveText('Suggestion unavailable');
  await expect(carousels.text('This suggestion is no longer waiting.')).toBeVisible();
});

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test(`suggestions at ${size.name} in ${appearance.name}`, async ({ shell, carousels }) => {
      await shell.view(size, appearance);
      await shell.open('/carousels');
      await carousels.filter('Suggested');
      await expectReflow(carousels, 'Suggested', {
        suggest: carousels.suggest,
        review: carousels.link('Review By the sea'),
        dismiss: carousels.button('Dismiss By the sea'),
      });
      await carousels.checkAccessibility();
      await carousels.review('By the sea');
      await expect(carousels.why).toBeVisible();
      await expect(carousels.reason('Feeding time')).toBeVisible();
      await expect(carousels.button('Save draft')).toBeVisible();
      // The preview is a strip that scrolls by itself, so only the page's own width is checked here.
      expect(await carousels.sidewaysScroll()).toBe(0);
      await carousels.checkAccessibility();
    });
  }
}
