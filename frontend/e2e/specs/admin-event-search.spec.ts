// Acceptance Test
// Traces to: L2-115, L2-250, L2-251, L2-252, L2-405
// Description: Editors can share a filtered event inventory including drafts.
import { expect, test } from '../fixtures/admin';
import { score } from '../fixtures/admin-scores';
import { appearances } from '../fixtures/reflow';

const activities = ['swimming', 'skating', 'pottery', 'reading', 'unused'];
test.beforeEach(({ api }) => {
  const tags = [['swimming', 'skating'], ['pottery'], ['skating'], ['reading'], []];
  const facts = Object.fromEntries(
    api.data.events.map(({ id }, i) => [
      id,
      {
        activity: tags[i],
        startTime: i === 1 ? '10:00' : '18:00',
        city: 'Toronto',
        category: 'Arts',
        price: i === 2 ? 25 : 0,
        minAge: i >= 3 ? 2 : 18,
        maxAge: i >= 3 ? 5 : 99,
        verified: i !== 3,
      },
    ]),
  );
  Object.assign(api.data, { today: '2026-06-13', activities, facts });
  score(api, 'seashore', { number: 71, proposed: 53 });
});

test('choose one, three, more or all activities and edit the same query', async ({ events }) => {
  await events.open();
  await expect(events.activities).toBeVisible();
  await events.findActivity('SWIM');
  await expect(events.button('pottery')).toBeHidden();
  await events.toggleByKeyboard('swimming');
  await expect(events.rows).toHaveCount(1);
  await events.findActivity('');
  await events.act('skating');
  await events.act('pottery');
  await expect(events.rows).toContainText([
    'Family print workshop',
    'Seashore safari',
    'Lantern parade',
  ]);
  await events.act('Query');
  await expect(events.query.input).toHaveValue(/activity IN \("swimming", "skating", "pottery"\)/);
  await events.act('reading');
  await events.act('unused');
  await expect(events.rows).toHaveCount(4);
  await expect(events.button('Remove unused')).toBeVisible();
  await events.act('All activities');
  await expect(events.rows).toHaveCount(5);
  await events.apply('ACTIVITY in ("swimming","pottery") AND price = 0');
  await events.act('Remove swimming');
  await expect(events.rows).toContainText(['Family print workshop']);
  await expect(events.rows).toHaveCount(1);
  await events.act('Remove pottery');
  await expect(events.button('All activities')).toHaveAttribute('aria-pressed', 'true');
  await expect(events.rows).toHaveCount(4);
});

test('text, query, filters, sort and review tabs combine and reload', async ({ events, api }) => {
  await events.open();
  await expect(events.button('Query')).toBeVisible();
  await events.search('Hove');
  await events.act('Query');
  await events.apply('minAge >= 18 AND date >= TODAY');
  await events.act('Filters');
  await events.act('Evening');
  await expect(events.field).not.toContainText(/Eligible|Drive|Distance/);
  await events.act('Filters');
  await events.act('skating');
  await events.orderBy('Title A–Z');
  await events.select('Needs images');
  await expect(events.rows).toContainText(['Lantern parade', 'Seashore safari']);
  await expect(events.tab('All')).toHaveAccessibleName('All 2');
  await expect(events.tab('Score review')).toHaveAccessibleName('Score review 1');
  await expect(events.tab('Drafts')).toHaveAccessibleName('Drafts 0');
  expect(api.requests.filter((x) => x === 'GET /api/admin/events')).toHaveLength(1);
  await expect(events.tab('Needs images')).toHaveAttribute('aria-selected', 'true');
  await events.reload();
  await expect(events.searchBox).toHaveValue('Hove');
  await expect(events.tab('Needs images')).toHaveAttribute('aria-selected', 'true');
  await expect(events.sort).toHaveValue('title ASC');
  await expect(events.rows).toContainText(['Lantern parade', 'Seashore safari']);
  await expect(events.button('Remove skating')).toBeVisible();
  await expect(events.button('Remove Evening')).toBeVisible();
  await events.select('Score review');
  await expect(events.status).toHaveText('1 event found');
  await events.select('Drafts');
  await events.clear();
  await expect(events.rows).toHaveCount(5);
  await events.expectPath('/events');
});

test('a household query cannot replace the last valid results', async ({ events }) => {
  await events.open();
  await expect(events.button('Query')).toBeVisible();
  await events.act('Query');
  await events.apply('price = 0');
  for (const expression of [
    'eligible = true',
    'driveMinutes < 10',
    'FROM "M5V 2T6"',
    'ORDER BY distance',
    'bad = 0',
  ]) {
    await events.apply(expression);
    await expect(events.alert).toBeVisible();
    await expect(events.rows).toHaveCount(4);
  }
});

test('ask writes a query from plain words and a saved query restores it', async ({ events }) => {
  await events.open();
  await expect(events.button('Ask')).toBeVisible();
  await events.act('Ask');
  await events.act('Free events tomorrow');
  await expect(events.prompt).toHaveValue('Free events tomorrow');
  await events.askFor('Reading');
  await expect(events.suggestion).toHaveText('activity IN ("reading")');
  await expect(events.rows).toHaveCount(5);
  await events.act('Use query');
  await expect(events.query.input).toHaveValue('activity IN ("reading")');
  await expect(events.rows).toHaveCount(1);
  await events.act('Save search');
  await events.nameSearch('Books');
  await events.act('Save');
  await expect(events.savedName).toBeHidden();
  await events.escape();
  await events.act('All activities');
  await expect(events.rows).toHaveCount(5);
  await events.act('Saved searches');
  await events.useSaved('Books');
  await expect(events.rows).toContainText(['Storytime']);
  await expect(events.rows).toHaveCount(1);
});

for (const appearance of [appearances[0], appearances[2]])
  test('filters reflow in ' + appearance.name, async ({ events }) => {
    await events.view({ width: 320, height: 800 }, appearance);
    await events.open();
    await expect(events.button('Filters')).toBeVisible();
    await events.act('Filters');
    await events.act('swimming');
    await events.checkAccessibility();
    for (const width of [320, 390, 768, 1024, 1440]) await events.fit(width);
    await events.checkAccessibility();
  });

test('saving a search keeps the free text with the filters', async ({ events }) => {
  await events.open();
  await events.search('Hove');
  await events.act('Filters');
  await events.act('Free');
  await events.act('Filters');
  await expect(events.rows).toHaveCount(2);
  await events.act('Save search');
  await events.nameSearch('Free in Hove');
  await events.act('Save');
  await expect(events.savedName).toBeHidden();
  await events.escape();
  await events.search('Library');
  await expect(events.rows).toHaveCount(1);
  await expect(events.searchBox).toHaveValue('Library');
  await events.act('Clear filters');
  await events.act('Saved searches');
  await events.useSaved('Free in Hove');
  await expect(events.rows).toHaveCount(2);
  await expect(events.rows).toContainText(['Family print workshop', 'Seashore safari']);
});

test('day, age, price, score and another condition narrow the list together', async ({
  events,
}) => {
  await events.open();
  await events.act('Filters');
  await events.act('Today');
  await events.fromAge(8);
  await events.act('Up to $20');
  await expect(events.rows).toHaveCount(2);
  await events.addCondition('organiser', 'Brighton Museums');
  await expect(events.rows).toHaveCount(1);
  await expect(events.rows).toContainText(['Family print workshop']);
  await events.act('Remove Brighton Museums');
  await events.raiseScore();
  await expect(events.rows).toHaveCount(1);
  await expect(events.rows).toContainText(['Seashore safari']);
  await events.act('Reset');
  await expect(events.rows).toHaveCount(5);
});

test('a search with no matches clears the activity lookup and the selected activity', async ({
  events,
}) => {
  await events.open();
  await events.findActivity('unused');
  await events.act('unused');
  await expect(events.status).toHaveText('No events found');
  await events.clear();
  await expect(events.activities).toHaveValue('');
  await expect(events.button('All activities')).toHaveAttribute('aria-pressed', 'true');
  await expect(events.rows).toHaveCount(5);
});
