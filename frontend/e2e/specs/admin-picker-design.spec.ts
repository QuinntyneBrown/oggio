// Acceptance Test
// Traces to: L2-248, L2-250, L2-251
// Description: The picker fills the window, with filters that write the query, a table of results and a tray.
import { expect, test } from '../fixtures/admin';
import { appearances } from '../fixtures/reflow';

const [light] = appearances;

test.beforeEach(({ api }) => {
  api.sample = true;
});

for (const [width, height] of [
  [320, 640],
  [390, 844],
  [768, 1024],
  [992, 768],
  [1440, 900],
] as const)
  test(`the picker fills a ${width} px window and keeps its actions in view`, async ({
    shell,
    carousels,
    picker,
  }) => {
    await shell.view({ width, height }, light);
    await shell.open('/carousels/new');
    await carousels.openPicker();
    expect(await picker.box(picker.panel)).toEqual({ x: 0, y: 0, width, height });
    await picker.noOverflow();
    await expect(picker.action('Cancel')).toBeInViewport({ ratio: 1 });
    await expect(picker.action('Use these events')).toBeInViewport({ ratio: 1 });
    // Filters stand beside the results from LG, and behind a button below it.
    const wide = width >= 992;
    await expect(picker.rail).toBeVisible({ visible: wide });
    await expect(picker.filterButton).toBeVisible({ visible: !wide });
    // The columns are named once, at the top of the table, from XL.
    await expect(picker.columns).toBeVisible({ visible: width >= 1200 });
  });

test('a row is a table line on a wide screen and a card on a phone', async ({
  shell,
  carousels,
  picker,
}) => {
  await shell.view({ width: 1440, height: 900 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  const middle = async (text: string) => {
    const box = await picker.box(picker.cell(text));
    return box.y + box.height / 2;
  };
  const age = 'Ages 1–12';
  expect(Math.abs((await middle(age)) - (await middle('Sport')))).toBeLessThan(2);
  const title = await picker.box(picker.cell('Seashore safari'));
  const price = await picker.box(picker.cell('Free'));
  expect(price.x).toBeGreaterThan(title.x + title.width);
  await shell.fit(390);
  const name = await picker.box(picker.cell('Seashore safari'));
  const fact = await picker.box(picker.cell('Free'));
  expect(fact.y).toBeGreaterThan(name.y + name.height);
});

test('each filter writes the query and can be removed by name', async ({
  shell,
  carousels,
  picker,
}) => {
  await shell.view({ width: 1440, height: 1000 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.act('Eligible');
  await picker.act('Today');
  await picker.act('Afternoon');
  await picker.act('Evening');
  await picker.ages('3', '8');
  await picker.act('Up to $10');
  await picker.slide('Longest drive in minutes', 30);
  await picker.slide('Lowest Oggio score', 60);
  await picker.tick('Sport');
  await picker.tick('Hove Museum');
  await expect(picker.chips).toHaveText([
    'Eligible',
    'Today',
    'Afternoon, Evening',
    'Ages 3–8',
    'Up to $10',
    'Up to 30 min away',
    'Score 60+',
    'Sport',
    'Hove Museum',
  ]);
  await picker.act('Query');
  await expect(picker.query).toHaveValue(
    'eligible = true AND date = today AND ((startTime >= "12:00" AND startTime < "17:00") OR startTime >= "17:00")' +
      ' AND maxAge >= 3 AND minAge <= 8 AND price <= 10 AND driveMinutes <= 30 AND score >= 60' +
      ' AND category IN ("Sport") AND venue IN ("Hove Museum") ORDER BY startTime ASC',
  );
  await picker.act('Filters');
  await picker.act('Remove Score 60+');
  await picker.act('Remove Ages 3–8');
  await expect(picker.chips).toHaveCount(7);
  await picker.act('Morning');
  await expect(picker.chips.nth(2)).toHaveText('Morning, Afternoon, Evening');
  await picker.act('Reset');
  await expect(picker.chips).toHaveCount(0);
  await expect(picker.results).toHaveCount(4);
});

test('a filter narrows the list at once and does not ask the server again', async ({
  shell,
  carousels,
  picker,
}) => {
  await shell.view({ width: 1440, height: 1000 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await expect(picker.results).toHaveCount(4);
  const asked = picker.countSearches();
  await picker.act('Eligible');
  await picker.slide('Longest drive in minutes', 30);
  await picker.act('Free');
  await expect(picker.results).toHaveCount(1);
  expect(asked()).toBe(0);
  await carousels.find('workshop');
  await expect.poll(asked).toBeGreaterThan(0);
});

test('a list counts what each choice would leave', async ({ shell, carousels, picker }) => {
  await shell.view({ width: 1440, height: 1000 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await expect(picker.choice('Sport')).toContainText('4');
  await picker.act('Eligible');
  await expect(picker.choice('Sport')).toContainText('1');
  await picker.look('Find a venue', 'farm');
  await expect(picker.choice('City farm')).toBeVisible();
  await expect(picker.choice('Hove Museum')).toBeHidden();
});

test('on a phone the filters cover the results and give focus back', async ({
  shell,
  carousels,
  picker,
}) => {
  await shell.view({ width: 390, height: 844 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.openFilters();
  await expect(picker.rail).toBeFocused();
  await expect(picker.results.first()).toBeHidden();
  await picker.act('Eligible');
  await picker.checkAccessibility();
  await picker.act('Show 1 event');
  await expect(picker.filterButton).toBeFocused();
  await expect(picker.filterButton).toHaveText('Filter events · 1');
  await expect(picker.results).toHaveCount(1);
});

test('Escape closes the saved searches before the picker', async ({ shell, carousels, picker }) => {
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.act('Saved searches');
  await expect(picker.saved).toBeVisible();
  await carousels.escape();
  await expect(picker.saved).toBeHidden();
  await expect(picker.action('Saved searches')).toBeFocused();
  await carousels.escape();
  await expect(picker.dialog).toBeHidden();
  await expect(carousels.add).toBeFocused();
});

test('Query lists its fields and Ask offers examples', async ({ shell, carousels, picker }) => {
  await shell.view({ width: 1440, height: 900 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.act('Query');
  await picker.act('price Price (CAD)');
  await expect(picker.query).toBeFocused();
  await expect(picker.query).toHaveValue('price ');
  await picker.field.choose('=');
  await picker.field.choose('0');
  await picker.act('city City');
  await expect(picker.query).toHaveValue('price = 0 AND city ');
  await picker.act('Ask');
  await picker.act('Verified events, closest first');
  await expect(picker.prompt).toHaveValue('Verified events, closest first');
  await expect(picker.prompt).toBeFocused();
  await expect(picker.results).toHaveCount(4);
});
