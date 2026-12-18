// Acceptance Test
// Traces to: L2-328, L2-330, L2-343
// Description: Choose the events of a collection by a rule: see what it finds, what stops it and what it leaves out, and turn it into a hand-picked list.
import { expect, test } from '../fixtures/admin';
import { pickable, sampleCollections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

const swims = 'activity = "Swimming" ORDER BY date ASC';
const titles = (events = pickable) => events.map((event) => event.title);

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
  api.collections.opensWithRule = swims;
  api.collections.matches = { count: 24, events: pickable, noPicture: 3 };
});

test('shows what the rule finds today (L2-328 criteria 1, 2, 7 and 8)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await expect(collection.tabs).toHaveText([
    'Page',
    'Events · 24',
    'Places to eat · 0',
    'Email updates',
  ]);
  await expect(collection.thumbs('Everything in this collection')).toHaveCount(5);
  await collection.showTab(/Events/);
  await expect(collection.how).toContainText('New events that match join by themselves');
  await expect(collection.how).toContainText('Exactly these, in this order');
  await expect(collection.rule).toHaveValue(swims);
  await expect(collection.rule).toHaveAccessibleDescription(
    'Same language as the event picker. A collection can use activity, category, tag, date, startTime, price, age, minAge, maxAge, score, verified, city, venue, organiser, title and text.',
  );
  await expect(collection.found).toHaveText(
    '24 events match today · the list changes as listings do',
  );
  await expect(collection.titles).toHaveText(titles());
  await expect(collection.main).toContainText('and 18 more');
  await expect(collection.search).toBeHidden();
  await expect(collection.control('Remove Toddler soft play')).toBeHidden();
  await expect(collection.bar).toBeHidden();
  // It opened with its events, so nothing was asked again.
  expect(api.collections.rules).toEqual([]);

  await expect(collection.pictures).toHaveText(
    '3 more match but have no picture, so they’re left out.',
  );
  await collection.openPictures();
  await collection.showsNeedsImages();
});

test('works out a rule once typing pauses, and saves it (L2-328 criterion 7)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Events/);
  api.collections.matches = { count: 1, events: pickable.slice(2, 3), noPicture: 0 };
  await collection.writeRule('price = 0');
  await expect(collection.found).toHaveText(
    '1 event matches today · the list changes as listings do',
  );
  await expect(collection.titles).toHaveText(['Parent and tot swim']);
  await expect(collection.tabs.nth(1)).toHaveText('Events · 1');
  await expect(collection.pictures).toBeHidden();
  expect(api.collections.rules).toEqual(['price = 0']);

  await collection.submit();
  await expect(collection.bar).toBeHidden();
  expect(api.collections.saved[0]).toMatchObject({ mode: 'rule', rule: 'price = 0', eventIds: [] });
  await expect(collection.rule).toHaveValue('price = 0');

  api.collections.matches = { count: 0, events: [], noPicture: 0 };
  await collection.writeRule('price = 1');
  await expect(collection.found).toHaveText('No events match today.');
  await expect(collection.rows).toHaveCount(0);
  await collection.writeRule('');
  await expect(collection.found).toHaveText('Enter a rule to see its events.');
  await expect(collection.tabs.nth(1)).toHaveText('Events · 0');
});

test('a rule with an error says so and stops a save and a publish (L2-328 criteria 3 and 4)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Events/);
  const broken = 'activity = "Swimming" AND driveMinutes <= 30';
  const error = 'driveMinutes needs a household, so a collection can’t use it. (column 27)';
  await collection.writeRule(broken);
  await expect(collection.alert).toHaveText(error);
  await expect(collection.found).toHaveText('Fix the rule to see its events.');
  await expect(collection.rows).toHaveCount(0);
  await expect(collection.tabs.nth(1)).toHaveText('Events · 24');
  expect(api.collections.rules).toEqual([]);

  await collection.showTab(/Page/);
  await collection.submit();
  await expect(collection.rule).toBeFocused();
  expect(api.collections.saved).toEqual([]);

  await collection.showTab(/Page/);
  await collection.askToPublish();
  await expect(collection.gaps).toHaveText([error.replace(/\.$/, '')]);
  await collection.fix('driveMinutes needs');
  await expect(collection.rule).toBeFocused();
  await collection.writeRule('occasion > 5');
  await expect(collection.ruleError).toHaveText(
    'occasion is worked out on each device, so a collection can’t use it. (column 1)',
  );
  await collection.writeRule(swims);
  await expect(collection.gaps).toHaveCount(0);
  await expect(collection.titles).toHaveText(titles());
});

test('shows why the server refused a rule, and when it can’t be reached (L2-328 criterion 3)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Events/);
  const detail = 'Check the double quotes. (column 9)';
  api.collections.refusals.push({ status: 400, json: { field: 'rule', detail } });
  await collection.writeRule('title = "a"');
  await expect(collection.alert).toHaveText(detail);
  await expect(collection.found).toHaveText('Fix the rule to see its events.');

  api.collections.refusals.push({ status: 503 });
  await collection.writeRule('price = 0');
  await expect(collection.alert).toContainText('Couldn’t find its events. Try again.');
  await collection.act('Try again');
  await expect(collection.titles).toHaveText(titles());
  await expect(collection.alert).toBeHidden();
});

test('a rule’s events become a hand-picked list (L2-328 criterion 1)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.showTab(/Events/);
  await collection.chooseBy('Hand-picked');
  await expect(collection.rule).toBeHidden();
  await expect(collection.main).toContainText('6 events in this order');
  await expect(collection.titles).toHaveText(titles());
  await collection.pressControl('Remove Toddler soft play');

  // Looking at the rule and coming back loses nothing.
  await collection.chooseBy('By a rule');
  await expect(collection.rule).toHaveValue(swims);
  await expect(collection.found).toContainText('24 events match today');
  await collection.chooseBy('Hand-picked');
  await expect(collection.rows).toHaveCount(5);

  // A new rule starts a new list.
  await collection.chooseBy('By a rule');
  api.collections.matches = { count: 2, events: pickable.slice(0, 2), noPicture: 0 };
  await collection.writeRule('price = 0');
  await expect(collection.rows).toHaveCount(2);
  await collection.chooseBy('Hand-picked');
  await expect(collection.titles).toHaveText(titles(pickable.slice(0, 2)));
  await collection.submit();
  await expect(collection.bar).toBeHidden();
  expect(api.collections.saved[0]).toMatchObject({ mode: 'picked', eventIds: ['e0', 'e1'] });
});

test('a collection with no rule yet starts with an empty one (L2-328 criterion 1)', async ({
  api,
  collection,
}) => {
  api.collections.opensWithRule = null;
  await collection.openAt();
  await collection.showTab(/Events/);
  await collection.chooseBy('By a rule');
  await expect(collection.rule).toHaveValue('');
  await expect(collection.found).toHaveText('Enter a rule to see its events.');
  await collection.chooseBy('Hand-picked');
  await expect(collection.rows).toHaveCount(3);
  await expect(collection.bar).toBeHidden();
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`fits ${width}px in ${appearance.name} (L2-343 criteria 1, 7 and 8)`, async ({
      collection,
    }) => {
      await collection.view({ width, height: 840 }, appearance);
      await collection.openAt();
      await collection.showTab(/Events/);
      await expect(collection.rows).toHaveCount(6);
      await collection.fit(width);
      await collection.checkAccessibility();
      expect(await collection.smallTargets()).toEqual([]);
      await collection.writeRule('driveMinutes <= 30');
      await expect(collection.alert).toBeVisible();
      await collection.fit(width);
      await collection.checkAccessibility();
    });
  }
}
