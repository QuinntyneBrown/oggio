// Acceptance Test
// Traces to: L2-339, L2-343
// Description: An admin lets families sign up for a collection's emails, chooses how often they go and writes the next one.
import { expect, test } from '../fixtures/admin';
import { pickable, sampleCollections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
});

test('shows the counts, how often updates go and the next email (criteria 1 to 5)', async ({
  api,
  collection,
}) => {
  api.collections.opensWith = pickable;
  await collection.openAt();
  await collection.showTab(/Email updates/);
  await expect(collection.signups).toBeChecked();
  await expect(collection.signups).toHaveAccessibleDescription(
    'Shows a signup box on the page and sends an HTML email to everyone on the list.',
  );
  await expect(collection.mailFacts).toHaveText([
    /^\s*Subscribers\s*1,284\s*\+46 this week\s*$/,
    /^\s*Last sent\s*Thu 11 Jun\s*$/,
    /^\s*Next\s*Thu 18 Jun, 17:00\s*$/,
  ]);
  await expect(collection.cadences).toHaveCount(3);
  await expect(collection.cadence('Weekly')).toBeChecked();
  await expect(collection.cadence('Weekly')).toHaveAccessibleName('Weekly Thursdays at 17:00');
  await collection.send('Monthly');
  await expect(collection.mailFacts.last()).toHaveText(/Mon 6 Jul, 08:00/);
  await collection.send('When events are added');
  await expect(collection.mailFacts.last()).toHaveText(/When events are added/);
  await expect(collection.nextEmail).toContainText('6 new in Summer by the Water');
  await expect(collection.mailed).toHaveCount(6);
  await expect(collection.mailed.first()).toContainText('Toddler soft play');
  await expect(collection.headline).toHaveAttribute('placeholder', '6 new in Summer by the Water');
});

test('saves the choices with the rest of the collection (criteria 4 and 5)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Email updates/);
  await collection.send('Monthly');
  await collection.write('headline', ' Three ways to cool off ');
  await expect(collection.nextEmail).toContainText('24 / 80');
  await collection.write('mailIntro', 'Here’s what’s new by the water.');
  await expect(collection.nextEmail).toContainText('Used for the next email only, then cleared.');
  await collection.submit();
  await expect(collection.status.filter({ hasText: 'Draft saved' })).toBeVisible();
  expect(api.collections.saved.at(-1)?.emails).toEqual({
    on: true,
    every: 'monthly',
    headline: 'Three ways to cool off',
    intro: 'Here’s what’s new by the water.',
  });
  await expect(collection.bar).toBeHidden();
});

test('turned off, it says what publishing does and the preview loses its signup (criterion 6)', async ({
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Email updates/);
  await expect(collection.previewBlocks.last()).toContainText('New dates every week');
  await collection.setSignups(false);
  await expect(collection.banner).toHaveText(
    'The 1,284 subscribers stay on the list. Once you publish, the page loses its signup box and nothing is sent until you turn updates back on.',
  );
  await expect(collection.nextEmail).toHaveCount(0);
  await expect(collection.previewBlocks.last()).not.toContainText('New dates every week');
  await expect(collection.bar).toBeVisible();
  await collection.setSignups(true);
  await expect(collection.bar).toBeHidden();
});

test('says when the server cannot send yet (criterion 7)', async ({ api, collection }) => {
  api.collections.emailsReady = false;
  await collection.openAt();
  await expect(collection.sections).toContainText(
    'Email updates can’t go out yet, so the page leaves this out',
  );
  await collection.showTab(/Email updates/);
  await expect(collection.banner).toHaveText(
    'Email updates can’t go out yet Oggio’s email delivery, sender and postal address need setting up on the server first. Until then the page shows no signup box.',
  );
  await expect(collection.signups).toBeDisabled();
  await expect(collection.cadence('Weekly')).toBeDisabled();
  await expect(collection.previewBlocks.last()).not.toContainText('New dates every week');
});

test('a list with nobody and nothing to send says so (criterion 2)', async ({
  api,
  collection,
}) => {
  api.collections.rows[0].subscribers = 0;
  api.collections.opensWith = [];
  api.collections.emailFacts = { ...api.collections.emailFacts, thisWeek: 0, lastSent: null };
  await collection.openAt();
  await collection.showTab(/Email updates/);
  await expect(collection.mailFacts).toHaveText([
    /Subscribers\s*0\s*None yet/,
    /Last sent\s*Never/,
    /Next/,
  ]);
  await expect(collection.nextEmail).toContainText('Nothing new to send yet.');
  await expect(collection.testEmail).toBeDisabled();
});

test('a refused headline opens the tab, and the counts can be asked for again', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Email updates/);
  await expect(collection.mailFacts).toHaveCount(3);
  await collection.write('headline', 'Cool');
  await collection.showTab(/Page/);
  const detail = 'Use up to 80 characters.';
  api.collections.refusals.push({ status: 400, json: { field: 'headline', detail } });
  // The tab asks for its counts again when it opens.
  api.collections.refusals.push({ status: 500 });
  await collection.submit();
  await expect(collection.headline).toBeFocused();
  await expect(collection.nextEmail).toContainText(detail);
  await expect(collection.main).toContainText('Couldn’t load the email updates. Try again.');
  await collection.act('Try again');
  await expect(collection.mailFacts).toHaveCount(3);
});

test('sends a test of what is saved to the admin alone (criterion 5)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Email updates/);
  const release = await api.hold('collections/*/email/test');
  await collection.sendTest();
  await expect(collection.nextEmail).toContainText('Sending…');
  release();
  await expect(
    collection.status.filter({ hasText: 'Test email sent to ' + api.session.me!.email }),
  ).toBeVisible();
  expect(api.collections.tests).toHaveLength(1);

  // A test is of the saved draft, so changes are saved first.
  await collection.write('headline', 'Cool');
  await expect(collection.testEmail).toBeDisabled();
  await expect(collection.nextEmail).toContainText('Save your changes to send a test of them.');
  await collection.submit();
  await expect(collection.testEmail).toBeEnabled();
  await expect(collection.nextEmail).not.toContainText('Save your changes');

  const detail = 'You can send 5 tests an hour. Try again later.';
  api.collections.refusals.push({ status: 429, json: { detail } });
  await collection.sendTest();
  await expect(collection.main).toContainText(detail);
});

test('a test waits until the server can send', async ({ api, collection }) => {
  api.collections.emailsReady = false;
  await collection.openAt();
  await collection.showTab(/Email updates/);
  await expect(collection.mailed).toHaveCount(3);
  await expect(collection.testEmail).toBeDisabled();
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`emails fit ${width}px in ${appearance.name} (L2-343 criteria 1, 7 and 8)`, async ({
      collection,
    }) => {
      await collection.view({ width, height: 840 }, appearance);
      await collection.openAt();
      await collection.showTab(/Email updates/);
      await expect(collection.mailed).toHaveCount(3);
      await collection.fit(width);
      await collection.checkAccessibility();
      expect(await collection.smallTargets()).toEqual([]);
    });
  }
}
