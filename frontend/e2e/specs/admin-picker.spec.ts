// Acceptance Test
// Traces to: L2-117, L2-145, L2-248, L2-249, L2-250, L2-251
// Description: Stage ordered carousel choices or one ready Welcome preview without publishing.
import { test, expect } from '../fixtures/admin';

test('the numbered tray can clear pending choices without editing the carousel', async ({
  picker,
  shell,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await carousels.tick('Lantern parade');
  await carousels.tick('Family print workshop');
  await expect(picker.tray).toContainText('2 of 30');
  await expect(picker.action('Remove 1. Lantern parade')).toBeVisible();
  await picker.act('Clear');
  await expect(picker.action('Use these events')).toBeDisabled();
  await picker.act('Cancel');
  await expect(carousels.add).toBeFocused();
  await expect(carousels.picks).toHaveCount(0);
});

test('Choose event replaces only the home preview and explains unavailable covers', async ({
  picker,
  home,
  api,
}) => {
  await home.open();
  const live = api.data.defaultId;
  await expect(home.button('Choose event')).toBeVisible();
  await picker.start();
  await expect(picker.option('Lantern parade')).toBeDisabled();
  await expect(picker.dialog).toContainText('Needs a cover image');
  await expect(picker.dialog).toContainText('2 ready');
  await picker.choose('Family print workshop');
  await picker.choose('Seashore safari');
  await expect(picker.option('Family print workshop')).not.toBeChecked();
  await picker.choose('Family print workshop');
  await picker.act('Preview event');
  await expect(home.previewTitle).toHaveText('Family print workshop');
  expect(api.data.defaultId).toBe(live);
  await picker.discard();
  await expect(home.previewTitle).toHaveText('Seashore safari');
});

test('the fictional household warning refreshes reasons without losing any selection', async ({
  shell,
  carousels,
  api,
}) => {
  api.sample = true;
  await shell.open('/carousels/new');
  await carousels.openPicker();
  for (const item of api.data.events.filter((e) => e.published)) await carousels.tick(item.title);
  await carousels.apply(4);
  await expect(carousels.main).toContainText(
    '1 of 4 events qualifies for this sample household. Add 2 more qualifying events to appear on Today.',
  );
  await expect(carousels.picks).toHaveCount(4);
  await expect(carousels.picks.first()).toContainText('Leave by');
  api.departed = true;
  await carousels.act('Refresh check');
  await expect(carousels.main).toContainText('0 of 4 events qualify');
  await carousels.checkAccessibility();
  await carousels.openPicker();
  await expect(carousels.event('Lantern parade')).toBeDisabled();
});

const example =
  'date = today AND startTime > "16:00" AND price = 0 AND activity IN ("Swimming", "Skating") AND driveMinutes <= 30 AND eligible = true ORDER BY startTime ASC';

test('visual criteria and a validated query share results and preserve selections', async ({
  shell,
  carousels,
  api,
  picker,
}) => {
  api.sample = true;
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await carousels.tick('Lantern parade');
  await expect(picker.action('Query')).toBeVisible();
  await picker.filter('date', '=', 'today');
  await picker.filter('startTime', '>', '16:00');
  await picker.filter('price', '=', '0');
  await picker.filter('activity', 'IN', 'Swimming, Skating');
  await picker.filter('driveMinutes', '<=', '30');
  await picker.filter('eligible', '=', 'true');
  await expect(picker.results).toHaveCount(1);
  await expect(picker.results).toContainText(['Family print workshop']);
  await picker.act('Query');
  await expect(picker.query).toHaveValue(example);
  await picker.run('prize = 0');
  await expect(picker.dialog).toContainText('Unknown field');
  await expect(picker.results).toHaveCount(1);
  await picker.run(example);
  await picker.act('Filters');
  await expect(picker.results).toContainText(['Family print workshop']);
  await picker.act('Query');
  await expect(picker.query).toHaveValue(example);
  await picker.act('Clear filters');
  await expect(carousels.event('Lantern parade')).toBeChecked();
});

test('one personal saved search across destinations keeps the cover rule', async ({
  api,
  shell,
  home,
  picker,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.act('Query');
  await picker.run('title ~ "Lantern" ORDER BY score DESC');
  await expect(picker.action('Saved searches')).toBeVisible();
  await picker.act('Saved searches');
  await picker.nameSearch('Lights');
  await picker.act('Save search');
  await picker.act('Rename Lights');
  await picker.nameSearch('Parades');
  await picker.act('Save name');
  await carousels.tick('Lantern parade');
  await expect(picker.tray).toContainText('1 of 30');
  await picker.act('Cancel');
  await home.open();
  await picker.start();
  await picker.act('Saved searches');
  await picker.act('Use Parades');
  await expect(picker.results).toHaveCount(1);
  await expect(picker.option('Lantern parade')).toBeDisabled();
  await picker.act('Cancel');
  const previous = api.session.me!;
  api.session.me = { ...previous, id: 'another-owner' };
  await home.open();
  await picker.start();
  await picker.act('Saved searches');
  await expect(picker.dialog).toContainText('No saved searches');
  api.session.me = previous;
  await home.open();
  await picker.start();
  await picker.act('Saved searches');
  await picker.act('Delete Parades');
  await expect(picker.dialog).toContainText('No saved searches');
});
