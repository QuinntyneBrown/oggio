// Acceptance Test
// Traces to: L2-129, L2-130, L2-131, L2-132
// Description: Override a score with a public reason, go back to the engine, and decide on a held change.
import { expect, test } from '../fixtures/admin';
import { score, unscored } from '../fixtures/admin-scores';
import { appearances } from '../fixtures/reflow';

const reason = 'Half the trail is closed for repairs until July.';
const overridden = {
  number: 88,
  engineNumber: 84,
  overridden: true,
  note: { name: 'Tom Okafor', at: '2026-06-02T13:30:00Z', reason },
};

test('starts from the engine score and keeps number, slider and verdict in step', async ({
  scorePage,
  api,
}) => {
  score(api, 'seashore');
  unscored(api, 'story');
  await scorePage.open();
  await scorePage.openOverride();
  await expect(scorePage.number).toHaveValue('91');
  await expect(scorePage.sheet).toContainText('Engine: 91');
  await expect(scorePage.sheet).toContainText('Family favourite');
  await expect(scorePage.sheet).toContainText('Your score stays until someone reverts it.');
  await expect(scorePage.setButton(91)).toBeDisabled();
  await scorePage.slide('ArrowLeft');
  await expect(scorePage.number).toHaveValue('90');
  await scorePage.typeNumber('84');
  await expect(scorePage.slider).toHaveValue('84');
  await expect(scorePage.sheet).toContainText('Worth the trip');
  await scorePage.typeNumber('101');
  await expect(scorePage.sheet).toContainText('Choose a whole number from 0 to 100.');
  await expect(scorePage.setButton(84)).toBeDisabled();
  await expect(scorePage.sheet).toBeVisible();
  await scorePage.escape();
  await expect(scorePage.sheet).toBeHidden();
  await expect(scorePage.override).toBeFocused();

  await scorePage.open('story');
  await scorePage.openOverride();
  await expect(scorePage.number).toHaveValue('70');
  await expect(scorePage.sheet).toContainText('Engine: New');
});

test('needs a reason, survives a failed save, and publishes the override', async ({
  scorePage,
  api,
}) => {
  score(api, 'seashore');
  await scorePage.open();
  await scorePage.openOverride();
  await scorePage.typeNumber('84');
  await expect(scorePage.sheet).toContainText('Shown to families beside “Reviewed by Oggio”.');
  await scorePage.typeReason('  Too short, sorry   ');
  await scorePage.save(84);
  await expect(scorePage.reason).toHaveAttribute('aria-invalid', 'true');
  await expect(scorePage.sheet).toContainText(
    'Say why in at least 20 characters — families will read this.',
  );
  expect(api.decisions).toEqual([]);

  await scorePage.typeReason(reason);
  await api.failNext('events/seashore/score/override');
  await scorePage.save(84);
  await expect(scorePage.sheet).toContainText('Couldn’t save the score.');
  await expect(scorePage.number).toHaveValue('84');
  await expect(scorePage.reason).toHaveValue(reason);

  const release = await api.hold('events/seashore/score/override');
  await scorePage.save(84);
  await expect(scorePage.reason).toHaveAttribute('readonly', '');
  await expect(scorePage.cancel).toBeDisabled();
  await scorePage.escape();
  await expect(scorePage.sheet).toBeVisible();
  release();
  await expect(scorePage.sheet).toBeHidden();
  await expect(
    scorePage.text('Score overridden. Families see it with “Reviewed by Oggio”.'),
  ).toBeVisible();
  await expect(scorePage.card).toContainText('84');
  await expect(scorePage.card).toContainText('Set by Priya Shah, Today');
  await expect(scorePage.change).toBeFocused();
  expect(api.decisions).toEqual([{ decision: 'override', number: 84, reason, version: 'v1' }]);
});

test('reverts to the engine only when confirmed', async ({ scorePage, api }) => {
  score(api, 'seashore', overridden);
  await scorePage.open();
  await scorePage.openRevert();
  await expect(scorePage.revertDialog).toHaveAccessibleName('Go back to the engine’s 84?');
  await expect(scorePage.revertDialog).toContainText(
    'Tom Okafor’s score of 88 and its reason come off the event. Families see 84 from now, and the nightly re-score takes over again.',
  );
  await scorePage.keep(88);
  await expect(scorePage.revert).toBeFocused();
  await scorePage.openRevert();
  await expect(scorePage.revertDialog).toBeVisible();
  await scorePage.escape();
  await expect(scorePage.revertDialog).toBeHidden();
  expect(api.decisions).toEqual([]);

  await scorePage.openRevert();
  await api.failNext('events/seashore/score/revert');
  await scorePage.useEngine();
  await expect(scorePage.revertDialog).toContainText('Your override is still live.');
  await scorePage.useEngine();
  await expect(scorePage.text('Back to the engine’s score.')).toBeVisible();
  await expect(scorePage.card).toContainText('84');
  await expect(scorePage.override).toBeFocused();
});

test('shows a held change and accepts it or sets another score', async ({ scorePage, api }) => {
  const held = {
    number: 71,
    engineNumber: 71,
    proposed: 53,
    cause: 'Recent reviews mention rained-off screenings.',
  };
  score(api, 'seashore', held);
  score(api, 'print', { ...held, proposed: 90 });
  await scorePage.open();
  await expect(scorePage.notice).toHaveAccessibleName(
    'The engine wants to drop this from 71 to 53',
  );
  await expect(scorePage.notice).toContainText(
    'Recent reviews mention rained-off screenings. Families still see 71 until you decide.',
  );
  await expect(scorePage.familiesSee).toContainText('71');
  await scorePage.accept(53);
  await expect(scorePage.text('New score accepted and live.')).toBeVisible();
  await expect(scorePage.notice).toHaveCount(0);
  await expect(scorePage.card).toContainText('53');

  await scorePage.open('print');
  await expect(scorePage.notice).toHaveAccessibleName(
    'The engine wants to raise this from 71 to 90',
  );
  await scorePage.openOwn();
  await scorePage.typeNumber('75');
  await scorePage.typeReason(reason);
  await scorePage.save(75);
  await expect(scorePage.notice).toHaveCount(0);
  await expect(scorePage.card).toContainText('75');
});

test('keeps the first of two decisions', async ({ scorePage, api }) => {
  const page = score(api, 'seashore', { number: 71, engineNumber: 71, proposed: 53 });
  await scorePage.open();
  await expect(scorePage.notice).toBeVisible();
  api.scores.set('seashore', { ...page, number: 53, proposed: null, version: 'v2' });
  await scorePage.accept(53);
  await expect(
    scorePage.text('This score changed while you were deciding. Here is the latest.'),
  ).toBeVisible();
  await expect(scorePage.card).toContainText('53');
  expect(api.decisions).toEqual([]);
});

test('disables both actions while re-scoring', async ({ scorePage, api }) => {
  score(api, 'seashore');
  await scorePage.open();
  const release = await api.hold('events/seashore/score/rescore');
  await scorePage.requestRescore();
  await expect(scorePage.override).toBeDisabled();
  await expect(scorePage.rescore).toBeDisabled();
  release();
  await expect(scorePage.override).toBeEnabled();
});

for (const appearance of appearances)
  test(`fits the notice and sheet from 320 px in ${appearance.name}`, async ({
    scorePage,
    api,
  }) => {
    score(api, 'seashore', { number: 71, engineNumber: 71, proposed: 53, cause: reason });
    await scorePage.view({ width: 1280, height: 840 }, appearance);
    await scorePage.open();
    for (const width of [320, 767, 768, 1280]) {
      await scorePage.fit(width);
      await expect(scorePage.notice).toBeVisible();
      const notice = (await scorePage.notice.boundingBox())!;
      // Below MD each action takes the notice's full width.
      const action = (await scorePage.noticeActions.first().boundingBox())!;
      if (width < 768) expect(action.width).toBeGreaterThan(notice.width - 60);
    }
    await scorePage.checkAccessibility();
    await scorePage.fit(320);
    await scorePage.openOwn();
    await expect(scorePage.sheet).toBeVisible();
    await scorePage.checkAccessibility();
    // A bottom sheet on a phone, centred from MD.
    const sheet = (await scorePage.sheetActions.boundingBox())!;
    expect(Math.round(sheet.y + sheet.height)).toBe(840);
    await scorePage.fit(768);
    const centred = (await scorePage.sheetActions.boundingBox())!;
    expect(Math.abs(centred.x + centred.width / 2 - 384)).toBeLessThan(2);
    expect(centred.y + centred.height).toBeLessThan(840);
  });
