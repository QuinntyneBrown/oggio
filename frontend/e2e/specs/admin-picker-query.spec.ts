// Acceptance Test
// Traces to: L2-250, L2-085, L2-087
// Description: The picker's query is coloured by its parts and suggests the next word at the caret.
import { expect, test } from '../fixtures/admin';
import { appearances } from '../fixtures/reflow';

const [light] = appearances;

test.beforeEach(({ api }) => {
  api.sample = true;
});

test('a query is coloured by its parts, and a word that is not known is marked', async ({
  shell,
  carousels,
  picker,
}) => {
  await shell.view({ width: 1440, height: 900 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.act('Query');
  await picker.field.write('prize = 0 AND city = "North York" ORDER BY startTime ASC');
  await expect(picker.field.words('error')).toHaveText(['prize']);
  await expect(picker.field.words('field')).toHaveText(['city', 'startTime']);
  await expect(picker.field.words('value')).toHaveText(['0', '"North York"']);
  await expect(picker.field.words('keyword')).toHaveText(['AND', 'ORDER', 'BY', 'ASC']);
  expect(await picker.field.colour('field')).toBe(await picker.colour('--color-fg-accent'));
  expect(await picker.field.colour('value')).toBe(await picker.colour('--color-success-fg'));
});

for (const width of [320, 1440])
  test(`the colours sit on the text being edited at ${width} px`, async ({
    shell,
    carousels,
    picker,
  }) => {
    await shell.view({ width, height: 900 }, light);
    await shell.open('/carousels/new');
    await carousels.openPicker();
    await picker.act('Query');
    await picker.field.write(
      'price = 0 AND city IN ("Toronto", "North York") AND driveMinutes <= 30 AND score >= 60 ORDER BY startTime ASC',
    );
    expect(await picker.field.drift()).toEqual({ box: [0, 0, 0, 0], type: [], hidden: 0 });
    await picker.noOverflow();
  });

test('suggestions follow the caret and are taken with the arrows and Enter', async ({
  shell,
  carousels,
  picker,
}) => {
  await shell.view({ width: 1440, height: 900 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.act('Query');
  await picker.field.write('');
  await picker.field.type('pr');
  await expect(picker.field.options).toHaveText(['pricePrice (CAD)']);
  await expect(picker.field.active).toHaveCount(0);
  await picker.field.key('ArrowDown');
  await expect(picker.field.active).toHaveCount(1);
  await picker.field.key('Enter');
  await expect(picker.query).toHaveValue('price ');
  await expect(picker.query).toBeFocused();
  await picker.field.choose('=');
  await picker.field.type('0');
  // Enter runs the query unless the arrows have chosen a suggestion.
  await picker.field.key('Enter');
  await expect(picker.results).toHaveCount(4);
  await expect(picker.field.list).toBeHidden();
  await picker.field.type(' ');
  await picker.field.choose('AND');
  await picker.field.type('venue = ');
  // The values come from the events that are loaded.
  await expect(picker.field.option('"Hove Museum"')).toBeVisible();
  await picker.field.choose('"Hove Museum"');
  await picker.act('Apply');
  await expect(picker.results).toHaveCount(1);
});

test('a mistake is selected and explained, and the results stay', async ({
  shell,
  carousels,
  picker,
}) => {
  await shell.view({ width: 390, height: 844 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.act('Query');
  await picker.run('price = 0 AND prize = 0');
  await expect(picker.alert).toContainText('Unknown field. Try price.');
  await expect(picker.query).toBeFocused();
  await expect(picker.query).toHaveAccessibleDescription(/Unknown field/);
  await expect.poll(() => picker.field.selected()).toBe('prize');
  await expect(picker.field.list).toBeHidden();
  await expect(picker.results).toHaveCount(4);
});

test('a suggestion replaces only the word at the caret', async ({ shell, carousels, picker }) => {
  await shell.view({ width: 1440, height: 900 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.act('Query');
  await picker.field.write('pri AND score >= 60');
  await picker.field.key('Home');
  for (let i = 0; i < 3; i++) await picker.field.key('ArrowRight');
  await picker.field.choose('price');
  await expect(picker.query).toHaveValue('price AND score >= 60');
  await picker.field.type('= 0 ');
  await expect(picker.query).toHaveValue('price = 0 AND score >= 60');
});

test('Escape closes the suggestions, then the picker', async ({ shell, carousels, picker }) => {
  await shell.view({ width: 390, height: 844 }, light);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.act('Query');
  await picker.field.write('');
  await picker.field.type('c');
  await expect(picker.field.list).toBeVisible();
  await carousels.escape();
  await expect(picker.field.list).toBeHidden();
  await expect(picker.dialog).toBeVisible();
  await carousels.escape();
  await expect(picker.dialog).toBeHidden();
});

for (const appearance of appearances)
  test(`the open suggestions pass the accessibility checks ${appearance.name}`, async ({
    shell,
    carousels,
    picker,
  }) => {
    await shell.view({ width: 1440, height: 900 }, appearance);
    await shell.open('/carousels/new');
    await carousels.openPicker();
    await picker.act('Query');
    await picker.field.write('prize = 0 AND ');
    await picker.field.key('ArrowDown');
    await expect(picker.field.active).toHaveCount(1);
    await picker.checkAccessibility();
  });
