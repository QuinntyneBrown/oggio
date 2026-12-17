// Acceptance Test
// Traces to: L2-330, L2-343
// Description: Set when a collection goes live in Toronto time, see when that is, change it and cancel it.
import { expect, test } from '../fixtures/admin';
import { sampleCollections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

const little = '00000000-0000-4000-8000-000000000002';

test.beforeEach(async ({ api, collection }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
  // Friday evening in Toronto is already Saturday in London.
  await collection.stopClock('2027-01-09T02:30:00Z');
});

test('schedules a page for tomorrow morning in Toronto (L2-330 criteria 3 and 6)', async ({
  api,
  collection,
}) => {
  api.collections.rows[1] = { ...api.collections.rows[1], status: 'draft', goesLiveAt: null };
  await collection.openAt(little);
  await expect(collection.more).toBeHidden();
  await collection.askToPublish();
  await expect(collection.when).toHaveCount(2);
  await expect(collection.when.first()).toBeChecked();
  await expect(collection.date).toBeHidden();
  await collection.chooseLater();
  await expect(collection.question).toContainText('Toronto time');
  await expect(collection.date).toHaveValue('2027-01-09');
  await expect(collection.time).toHaveValue('07:00');
  await collection.checkAccessibility();

  await collection.setTime('', '');
  await collection.confirmPublish('Schedule');
  await expect(collection.date).toBeFocused();
  await expect(collection.date).toHaveAccessibleDescription(/Choose a date\./);
  await expect(collection.time).toHaveAccessibleDescription(/Choose a time\./);
  expect(api.collections.published).toEqual([]);

  await collection.setTime('2027-01-11', '07:00');
  const release = await api.hold('collections/*/publish');
  await collection.confirmPublish('Schedule');
  await expect(collection.scheduling).toBeDisabled();
  release();
  await expect(
    collection.status.filter({ hasText: 'Scheduled for Mon 11 Jan, 07:00' }),
  ).toBeVisible();
  await expect(collection.question).toBeHidden();
  await expect(collection.title).toBeFocused();
  await expect(collection.flag).toHaveText('Goes live Mon 11 Jan, 07:00');
  await expect(collection.foot).toContainText('Scheduled · it goes live Mon 11 Jan, 07:00');
  expect(api.collections.published).toMatchObject([
    { version: 1, name: 'Été en famille', goesLiveAt: '2027-01-11T07:00' },
  ]);
});

test('a refused time keeps the question open (L2-330 criterion 6)', async ({ api, collection }) => {
  await collection.openAt();
  await collection.write('tagline', 'Beaches and boats');
  const detail = 'Choose a time at least 5 minutes from now.';
  api.collections.refusals.push({ status: 400, json: { field: 'goesLiveAt', detail } });
  await collection.askToPublish();
  await collection.chooseLater();
  await collection.setTime('2027-01-08', '21:31');
  await collection.confirmPublish('Schedule');
  await expect(collection.time).toHaveAccessibleDescription(detail);
  await expect(collection.time).toBeFocused();
  await collection.checkAccessibility();

  await collection.setTime('2027-01-12', '07:00');
  await expect(collection.time).not.toHaveAccessibleDescription(detail);
  await collection.confirmPublish('Schedule');
  // The page is live already, so only its changes wait.
  await expect(collection.flag).toHaveText('Published');
  await expect(collection.foot).toContainText('Scheduled · your changes go live Tue 12 Jan, 07:00');
  await expect(collection.publish).toHaveText('Publish changes');
});

test('a schedule can be moved, or published now (L2-330 criteria 3 and 5)', async ({
  api,
  collection,
}) => {
  await collection.openAt(little);
  await collection.askToPublish();
  // The sample goes live at 7:00 on a summer morning.
  await expect(collection.when.last()).toBeChecked();
  await expect(collection.date).toHaveValue('2027-06-14');
  await expect(collection.time).toHaveValue('07:00');
  await collection.setTime('2027-01-11', '09:30');
  await collection.confirmPublish('Schedule');
  await expect(collection.flag).toHaveText('Goes live Mon 11 Jan, 09:30');

  await collection.askToPublish();
  await collection.chooseNow();
  await collection.confirmPublish();
  await expect(collection.flag).toHaveText('Published');
  await expect(collection.more).toBeHidden();
  expect(api.collections.published.map((x) => x.goesLiveAt)).toEqual(['2027-01-11T09:30', null]);
});

test('what is saved goes live at the time, so it must be finished (L2-330 criteria 1 and 4)', async ({
  api,
  collection,
}) => {
  await collection.openAt(little);
  await collection.write('tagline', '');
  await expect(collection.foot).toContainText(
    'Unsaved changes · what you save goes live Mon 14 Jun, 07:00',
  );
  await collection.submit();
  await expect(collection.toFix).toBeFocused();
  await expect(collection.toFix).toContainText('Fix 1 thing before publishing');
  expect(api.collections.saved).toEqual([]);
  await collection.write('tagline', 'Gentle outings');
  await collection.submit();
  await expect(collection.status.filter({ hasText: 'Draft saved' })).toBeVisible();
  await expect(collection.foot).toContainText('Scheduled · it goes live Mon 14 Jun, 07:00');
});

test('cancels a schedule and keeps what was typed (L2-330 criteria 7 and 11)', async ({
  api,
  collection,
}) => {
  await collection.openAt(little);
  await collection.write('tagline', 'Gentle outings');
  api.collections.refusals.push({ status: 500 });
  await collection.cancelSchedule();
  await expect(collection.alert.filter({ hasText: 'Couldn’t save. Try again.' })).toBeVisible();
  await expect(collection.flag).toContainText('Goes live');
  await collection.act('Try again');
  await expect(collection.status.filter({ hasText: 'Schedule cancelled' })).toBeVisible();
  await expect(collection.flag).toHaveText('Draft');
  await expect(collection.more).toBeHidden();
  await expect(collection.title).toBeFocused();
  await expect(collection.tagline).toHaveValue('Gentle outings');
  await expect(collection.foot).toContainText(
    'Unsaved changes · it stays a draft until you publish',
  );
  await expect(collection.history.first()).toContainText('cancelled the schedule');
  expect(api.collections.unscheduled).toEqual([1, 1]);
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`fits ${width}px in ${appearance.name} (L2-343 criteria 1, 7 and 8)`, async ({
      collection,
    }) => {
      await collection.view({ width, height: 840 }, appearance);
      await collection.openAt(little);
      await expect(collection.more).toBeVisible();
      await collection.fit(width);
      await collection.checkAccessibility();
      expect(await collection.smallTargets()).toEqual([]);
      expect(await collection.menuFits()).toBe(true);
      await collection.askToPublish();
      await expect(collection.time).toBeVisible();
      await collection.fit(width);
      await collection.checkAccessibility();
      expect(await collection.smallInQuestion()).toEqual([]);
    });
  }
}
