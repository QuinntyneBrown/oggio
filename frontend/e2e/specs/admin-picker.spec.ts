// Acceptance Test
// Traces to: L2-117, L2-145, L2-248, L2-249, L2-250, L2-251, L2-252
// Description: Stage ordered carousel choices or one ready Welcome preview without publishing.
import { test, expect } from '../fixtures/admin';
import { appearances } from '../fixtures/reflow';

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
  await expect(carousels.button('Add qualifying events')).toBeVisible();
  await carousels.act('Add qualifying events');
  await expect(carousels.event('Family print workshop')).toBeDisabled();
  await expect(carousels.event('Lantern parade')).toHaveCount(0);
  await carousels.escape();
  await expect(carousels.button('Add qualifying events')).toBeFocused();
  api.departed = true;
  await carousels.act('Refresh check');
  await expect(carousels.main).toContainText('0 of 4 events qualify');
  await carousels.checkAccessibility();
  await carousels.openPicker();
  await expect(carousels.event('Lantern parade')).toBeDisabled();
});

const ordered = ['Family swim', 'Family skating'];
const example =
  'date = today AND startTime > "16:00" AND price = 0 AND activity IN ("Swimming", "Skating") AND driveMinutes <= 30 AND eligible = true ORDER BY startTime ASC';

test('visual criteria and a validated query share results and preserve selections', async ({
  shell,
  carousels,
  api,
  picker,
}) => {
  api.swimAndSkate();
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
  await expect(picker.results).toHaveCount(2);
  await expect(picker.results).toContainText(ordered);
  await picker.act('Query');
  await expect(picker.query).toHaveValue(example);
  await picker.run('prize = 0');
  await expect(picker.dialog).toContainText('Unknown field');
  await expect(picker.results).toHaveCount(2);
  await picker.run(example);
  await picker.act('Filters');
  await expect(picker.results).toContainText(ordered);
  await picker.act('Query');
  await expect(picker.query).toHaveValue(example);
  await picker.act('Clear filters');
  await expect(carousels.event('Lantern parade')).toBeChecked();
});

test('a date range and an hour’s drive from a postal code survive a new order and Query', async ({
  shell,
  carousels,
  api,
  picker,
}) => {
  api.swimAndSkate();
  const day = api.data.events[0].isoDate;
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.between(day, day);
  await expect(picker.results).toHaveCount(4);
  await picker.near('nowhere');
  await expect(picker.dialog).toContainText('Enter a postal code');
  await picker.near('k1p 1j1');
  await expect(picker.results).toHaveCount(1);
  await expect(picker.results).toContainText(['Family swim']);
  await expect(picker.results).toContainText('45 min drive');
  await picker.sort('Most memorable');
  await picker.act('Query');
  await expect(picker.query).toHaveValue(
    `date >= "${day}" AND date <= "${day}" AND driveMinutes <= 60 FROM "K1P 1J1" ORDER BY occasion DESC`,
  );
  await picker.act('Filters');
  await picker.sort('Highest price');
  await expect(picker.results).toHaveCount(1);
  await picker.act('Stop measuring drives from K1P 1J1');
  await expect(picker.results).toHaveCount(4);
  await expect(picker.results.first()).toContainText('20 min drive');
  await picker.near('Z9Z 9Z9');
  await expect(picker.dialog).toContainText('Couldn’t measure drives from Z9Z 9Z9');
  await picker.act('Clear filters');
  await expect(picker.results).toHaveCount(4);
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
  await expect(picker.searchName).toHaveValue('Lights');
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

test('Ask proposes the same search on device and waits for approval', async ({
  shell,
  api,
  picker,
  carousels,
}) => {
  api.swimAndSkate();
  await picker.model(example);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await carousels.tick('Lantern parade');
  await expect(picker.action('Ask')).toBeVisible();
  await picker.ask();
  await expect(picker.query).toHaveValue(example);
  await expect(picker.results).toHaveCount(4);
  await expect(picker.tray).toContainText('1 of 30');
  await picker.act('Apply query');
  await expect(picker.results).toHaveCount(2);
  await expect(picker.results).toContainText(ordered);
  expect(picker.leaked).toEqual([]);
});

for (const response of ['unavailable', 'declined', 'malformed', 'publish everything', 'late']) {
  test('Ask preserves manual search on ' + response, async ({ shell, api, picker, carousels }) => {
    api.sample = true;
    await picker.model(response);
    await shell.open('/carousels/new');
    await carousels.openPicker();
    await picker.act('Query');
    await picker.run(example);
    await picker.ask();
    if (response === 'late') await picker.act('Cancel request');
    await expect(picker.dialog).toContainText('Filters and Query');
    await picker.act('Filters');
    await expect(picker.results).toHaveCount(1);
    await picker.act('Query');
    await expect(picker.query).toHaveValue(example);
    expect(picker.leaked).toEqual([]);
  });
}

for (const appearance of appearances.filter((theme) => theme.name !== 'Auto-dark')) {
  test(
    'picker keyboard, announcements and reflow in ' + appearance.name,
    async ({ shell, carousels, picker, api, home }) => {
      api.sample = true;
      for (const [i, event] of api.data.events.entries()) {
        event.venue = [
          'Maple Park, Toronto',
          'Oak Studio, Toronto',
          'Fern Valley, Toronto',
          'Birch Pool, Toronto',
          'Meadow Farm, Toronto',
        ][i];
        event.time = '4:30 PM – 5:30 PM';
      }
      await shell.view({ width: 1280, height: 840 }, appearance);
      await shell.open('/carousels/new');
      await carousels.openPicker();
      await carousels.tick('Family print workshop');
      await picker.capture('events-' + appearance.name);
      for (const width of [1280, 992, 768, 576, 360, 320]) {
        await picker.fit(width);
        await picker.noOverflow();
      }
      await picker.checkAccessibility();
      await expect(picker.filterField).toBeHidden();
      await picker.capture('phone-' + appearance.name);
      await picker.keyboard('Query');
      await picker.run('date = unknown');
      await expect(picker.query).toBeFocused();
      await expect(picker.dialog).toContainText('Use today');
      await picker.checkAccessibility();
      await picker.keyboard('Filters');
      await carousels.escape();
      await expect(carousels.add).toBeFocused();
      await home.open();
      await picker.start();
      await expect(picker.option('Lantern parade')).toBeDisabled();
      await picker.checkAccessibility();
      await picker.fit(1280);
      await picker.capture('home-' + appearance.name);
      await carousels.escape();
      await expect(home.button('Choose event')).toBeFocused();
    },
  );
}

test('Ask shows local model download progress and lets the editor cancel', async ({
  shell,
  carousels,
  picker,
}) => {
  await picker.model('download');
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await picker.ask();
  await expect(picker.dialog).toContainText('Downloading Chrome’s model… 42%');
  await picker.act('Cancel request');
  await expect(picker.dialog).toContainText('Request cancelled.');
  await picker.act('Query');
  await picker.run('title ~ "Lantern"');
  await expect(picker.results).toHaveCount(1);
});

test('the filter rail starts on Date and offers reversible shortcuts', async ({
  api,
  picker,
  carousels,
  shell,
}) => {
  api.sample = true;
  await picker.fit(1280);
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await expect(picker.filterField).toHaveValue('date');
  await picker.act('Eligible');
  await expect(picker.results).toHaveCount(1);
  await picker.act('Free');
  await picker.act('Remove filter eligible = true');
  await expect(picker.results).toHaveCount(4);
  await picker.act('Query');
  await expect(picker.query).toHaveValue('price = 0 ORDER BY startTime ASC');
});
