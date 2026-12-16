// Acceptance Test
// Traces to: L2-128, L2-129
// Description: See each event's live score, find the ones waiting for review, and re-score one without losing the live number.
import { expect, test } from '../fixtures/admin';
import { score, unscored } from '../fixtures/admin-scores';
import { appearances } from '../fixtures/reflow';

test('lists each live score, marks overrides and held changes, and filters to review', async ({
  events,
  api,
}) => {
  score(api, 'seashore', { number: 71, proposed: 53 });
  score(api, 'print', { number: 88, overridden: true });
  score(api, 'story', { number: 44 });
  await events.open();
  await events.fit(1280);
  await expect(events.columns).toContainText('Oggio score');
  await expect(events.scoreLink('Seashore safari')).toHaveText(
    /Oggio score\s*71\s*, Worth the trip\s*Score review:\s*71 → 53/,
  );
  await expect(events.scoreText('Family print workshop', 'Overridden')).toHaveCount(1);
  await expect(events.scoreLink('Family print workshop')).toContainText('Family favourite');
  await expect(events.scoreLink('Storytime')).toContainText('Not for most');
  await expect(events.scoreLink('Lantern parade')).toContainText('New: not enough to score yet');
  await events.checkAccessibility();

  await expect(events.tab('Score review')).toHaveAccessibleName('Score review 1');
  await events.moveFrom('Needs images', 'ArrowRight');
  await expect(events.tab('Score review')).toBeFocused();
  await expect(events.rows).toHaveCount(1);
  await expect(events.row('Seashore safari')).toBeVisible();
  await events.moveFrom('Score review', 'ArrowRight');
  await expect(events.tab('Drafts')).toBeFocused();
  await events.select('All');

  for (const width of [320, 390, 768, 991]) {
    await events.fit(width);
    await expect(events.scoreLink('Seashore safari')).toBeHidden();
    await expect(events.scoreText('Seashore safari', 'Score review')).toBeVisible();
    await expect(events.scoreBadge('Seashore safari')).toContainText('71');
    await expect(events.scoreText('Family print workshop', 'Overridden')).toBeVisible();
    await expect(events.scoreBadge('Lantern parade')).toContainText('New');
  }
  await events.fit(320);
  await events.checkAccessibility();
});

test('opens an event score from the row and from the menu', async ({ events, scorePage, api }) => {
  score(api, 'seashore');
  await events.open();
  await events.fit(1280);
  await events.openScore('Seashore safari');
  await events.expectPath('/events/seashore/score');
  await expect(scorePage.card).toContainText('91');
  await events.open();
  await events.fit(390);
  await events.openMenu('Seashore safari');
  await events.scoreAction();
  await events.expectPath('/events/seashore/score');
});

test('switches between Images and Score with Events still the destination', async ({
  images,
  scorePage,
  api,
}) => {
  score(api, 'seashore');
  await images.open('/events/seashore/images');
  await expect(scorePage.imagesTab).toHaveAttribute('aria-current', 'page');
  await scorePage.showScore();
  await scorePage.expectPath('/events/seashore/score');
  await expect(scorePage.scoreTab).toHaveAttribute('aria-current', 'page');
  await expect(scorePage.imagesTab).not.toHaveAttribute('aria-current', 'page');
  await expect(scorePage.eventsTab).toHaveAttribute('aria-current', 'page');
  await expect(scorePage.title).toHaveText('Seashore safari');
  await scorePage.showImages();
  await scorePage.expectPath('/events/seashore/images');
});

test('shows where the live number came from, its weighted breakdown and history', async ({
  scorePage,
  api,
}) => {
  score(api, 'seashore');
  unscored(api, 'story');
  score(api, 'print', {
    number: 88,
    engineNumber: 84,
    sources: 18,
    overridden: true,
    note: {
      name: 'Priya Shah',
      at: '2026-06-02T13:30:00Z',
      reason: 'The museum added a second room, so sessions are no longer crowded.',
    },
  });
  await scorePage.open();
  await expect(scorePage.card).toContainText('91');
  await expect(scorePage.card).toContainText('Family favourite');
  await expect(scorePage.card).toContainText('Engine score from 23 sources · Tue 9 Jun, 04:10');
  await expect(scorePage.text('Ratings and reasons by AI')).toBeVisible();
  await expect(scorePage.factors).toHaveCount(5);
  await expect(scorePage.factors.first()).toContainText(
    /What families say\s*× 35%\s*94\s*\+32\.9\s*Parents say/,
  );
  await expect(scorePage.factors.last()).toContainText(/70\s*\+7\.0/);
  await expect(scorePage.main).toContainText(/Engine score\s*91/);
  await expect(scorePage.history).toHaveText([
    'Engine scored 91 · Tue 9 Jun, 04:10',
    'First scored 89 · Thu 28 May, 04:10',
  ]);

  await scorePage.open('story');
  await expect(scorePage.card).toContainText('New');
  await expect(scorePage.card).toContainText('Not enough to score');
  await expect(scorePage.card).toContainText('Only 3 sources — the engine scores from 5');
  await expect(scorePage.factors.first()).toContainText('Not rated');
  await expect(scorePage.main).toContainText(/Engine score\s*Not enough sources/);

  await scorePage.open('print');
  await expect(scorePage.card).toContainText('88');
  await expect(scorePage.card).toContainText('Set by Priya Shah, Tue 2 Jun, 09:30');
  await expect(scorePage.card).toContainText('no longer crowded');
  await expect(scorePage.card).toContainText('Engine says 84 · 18 sources · Tue 9 Jun, 04:10');
  await expect(scorePage.rescore).toHaveCount(0);
});

test('re-scores on request, announces each outcome and keeps the live score on failure', async ({
  scorePage,
  api,
}) => {
  const current = score(api, 'seashore');
  api.rescores.push(
    { outcome: 'unchanged', page: current },
    { outcome: 'scored', page: { ...current, number: 86, engineNumber: 86 } },
    { outcome: 'held', page: { ...current, number: 86, engineNumber: 86, proposed: 62 } },
  );
  await scorePage.open();
  const release = await api.hold('events/seashore/score/rescore');
  await scorePage.requestRescore();
  await expect(scorePage.text('Re-scoring — reading 23 sources…')).toHaveRole('status');
  await expect(scorePage.rescore).toBeDisabled();
  release();
  await expect(scorePage.text('Re-scored. No change.')).toBeVisible();
  await expect(scorePage.rescore).toBeEnabled();
  await expect(scorePage.rescore).toBeFocused();

  await scorePage.requestRescore();
  await expect(scorePage.text('Re-scored. The score is now 86.')).toBeVisible();
  await expect(scorePage.card).toContainText('86');

  await scorePage.requestRescore();
  await expect(
    scorePage.text('Re-scored. A change from 86 to 62 is waiting for review.'),
  ).toBeVisible();
  await expect(scorePage.familiesSee).toContainText('86');

  await api.failNext('events/seashore/score/rescore', 502);
  await scorePage.requestRescore();
  await expect(scorePage.text('Couldn’t re-score. The live score has not changed.')).toBeVisible();
  await expect(scorePage.familiesSee).toContainText('86');
  await scorePage.retryRescore();
  await expect(scorePage.text('Re-scored. No change.')).toBeVisible();
});

test('has loading, failed and unavailable states', async ({ scorePage, api }) => {
  score(api, 'seashore');
  const release = await api.hold('events/seashore/score');
  await scorePage.open();
  await expect(scorePage.skeletons.first()).toBeVisible();
  await expect(scorePage.text('Loading the score')).toHaveRole('status');
  release();
  await expect(scorePage.card).toBeVisible();

  await api.failNext('events/seashore/score');
  await scorePage.open();
  await expect(scorePage.heading('Couldn’t load the score')).toBeVisible();
  await scorePage.checkAccessibility();
  await scorePage.reloadScore();
  await expect(scorePage.card).toBeVisible();

  await scorePage.open('gone');
  await expect(scorePage.text('This event is no longer available')).toBeVisible();
  await scorePage.checkAccessibility();
  await scorePage.returnToEvents();
  await scorePage.expectPath('/events');
});

for (const appearance of appearances)
  test(`places the card beside the breakdown from LG and reflows in ${appearance.name}`, async ({
    scorePage,
    api,
  }) => {
    score(api, 'seashore');
    await scorePage.view({ width: 1280, height: 840 }, appearance);
    await scorePage.open();
    for (const width of [320, 390, 575, 576, 991, 992, 1280]) {
      await scorePage.fit(width);
      const card = (await scorePage.card.boundingBox())!;
      const factor = (await scorePage.factors.first().boundingBox())!;
      if (width >= 992) expect(factor.x).toBeGreaterThan(card.x + card.width);
      else expect(factor.y).toBeGreaterThan(card.y + card.height);
      const button = (await scorePage.rescore.boundingBox())!;
      if (width < 576) expect(button.width).toBeGreaterThan(card.width - 60);
    }
    await scorePage.checkAccessibility();
    await scorePage.fit(320);
    await scorePage.checkAccessibility();
  });
