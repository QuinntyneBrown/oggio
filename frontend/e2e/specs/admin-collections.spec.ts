// Acceptance Test
// Traces to: L2-114, L2-325, L2-326, L2-343
// Description: Find a collection, copy its link, make a new one from a name, and reach every destination on a phone.
import { expect, test } from '../fixtures/admin';
import { sampleCollections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
});

test('lists collections with what each one is and who edited it last (L2-325 criteria 3 and 5)', async ({
  shell,
  collections,
}) => {
  await shell.open('/collections');
  await expect(shell.title).toHaveText('Collections');
  await expect(shell.current).toHaveText('Collections');
  await expect(
    collections.text(
      'Themed sets of events with their own page and email list. Use them to fill carousels on Today.',
    ),
  ).toBeVisible();
  await expect(collections.names).toHaveText([
    'Summer by the Water',
    'Été en famille',
    'Dinosaur Days',
  ]);
  const summer = collections.row('Summer by the Water');
  for (const words of [
    'Published',
    'Beaches, splash pads and paddling around Ottawa',
    '18 events · updates itself',
    '1,284 subscribers',
    'Edited 30 minutes ago by Priya Shah',
  ])
    await expect(summer).toContainText(words);
  const family = collections.row('Été en famille');
  for (const words of [
    'Goes live Mon 14 Jun, 07:00',
    '6 events · hand-picked',
    '0 subscribers',
    'Edited 3 hours ago by Ellie Marsh',
  ])
    await expect(family).toContainText(words);
  const dinosaurs = collections.row('Dinosaur Days');
  for (const words of ['Draft', '1 event · hand-picked', 'Emails off', 'by Tom Okafor'])
    await expect(dinosaurs).toContainText(words);
  await collections.checkAccessibility();
});

test('narrows the list by status and by name (L2-325 criterion 4)', async ({
  shell,
  collections,
}) => {
  await shell.open('/collections');
  await expect(collections.filterButtons).toHaveText([
    'All 3',
    'Published 1',
    'Scheduled 1',
    'Draft 1',
  ]);
  await expect(collections.filter('All')).toHaveAttribute('aria-pressed', 'true');
  await collections.chooseStatus('Draft');
  await expect(collections.names).toHaveText(['Dinosaur Days']);
  await collections.find('ete');
  await expect(collections.text('No collections match.')).toBeVisible();
  await collections.chooseStatus('All');
  await expect(collections.names).toHaveText(['Été en famille']);
  await collections.find('  SUMMER ');
  await expect(collections.names).toHaveText(['Summer by the Water']);
});

test('copies a link, and offers the page only once it is published (L2-325 criterion 6)', async ({
  shell,
  collections,
}) => {
  await collections.allowClipboard();
  await shell.open('/collections');
  await collections.copyLink('Dinosaur Days');
  await expect(collections.text('Link copied · oggio.ca/c/dinosaur-days')).toBeVisible();
  expect(await collections.clipboard()).toBe('https://oggio.ca/c/dinosaur-days');
  const page = collections.viewPage('Summer by the Water');
  await expect(page).toHaveAttribute('href', 'https://oggio.ca/c/summer-by-the-water');
  await expect(page).toHaveAttribute('target', '_blank');
  await expect(collections.viewPage('Dinosaur Days')).toHaveCount(0);
  await expect(collections.viewPage('Été en famille')).toHaveCount(0);
  await collections.edit('Summer by the Water');
  await collections.expectEditor('00000000-0000-4000-8000-000000000001');
  await expect(shell.title).toHaveText('Summer by the Water');
  await expect(shell.current).toHaveText('Collections');
  await shell.goBack();
  await collections.openByName('Summer by the Water');
  await expect(shell.title).toHaveText('Summer by the Water');
});

test('makes a draft from a name and opens it (L2-325 criteria 7 and 8)', async ({
  api,
  shell,
  collections,
}) => {
  await shell.open('/collections');
  await collections.start();
  await expect(collections.name).toBeFocused();
  await collections.submit();
  await expect(collections.dialog).toContainText('Enter a name.');
  await collections.enterName('  Été à la plage & more! ');
  await expect(collections.dialog).toContainText(
    'Its page will be at oggio.ca/c/ete-a-la-plage-more. It stays a draft until you publish.',
  );
  await collections.checkAccessibility();
  await collections.enterName('A!');
  await collections.submit();
  await expect(collections.dialog).toContainText('Use at least 3 letters or numbers.');
  await collections.enterName('Dinosaur Days');
  await expect(collections.dialog).not.toContainText('Use at least 3 letters or numbers.');
  await collections.submit();
  await expect(collections.dialog).toContainText(
    'oggio.ca/c/dinosaur-days is taken. Choose another name.',
  );
  await expect(collections.name).toHaveValue('Dinosaur Days');
  await collections.enterName('Rainy Day Rescues');
  await expect(collections.dialog).not.toContainText('is taken');

  const release = await api.hold('collections');
  await collections.submit();
  await expect(collections.button('Creating…')).toBeDisabled();
  await collections.submitByKeyboard();
  release();
  await collections.expectEditor('00000000-0000-4000-8000-000000000009');
  await expect(shell.title).toHaveText('Rainy Day Rescues');
  expect(api.collections.created).toEqual(['Dinosaur Days', 'Rainy Day Rescues']);
});

test('leaves without making anything, and keeps the name when the server fails (L2-325 criterion 7)', async ({
  api,
  shell,
  collections,
}) => {
  await shell.open('/collections');
  for (const leave of [() => collections.act('Cancel'), () => collections.escape()]) {
    await collections.start();
    await collections.enterName('Rainy');
    await leave();
    await expect(collections.dialog).toBeHidden();
    await expect(collections.create).toBeFocused();
  }
  await collections.start();
  await expect(collections.name).toHaveValue('');
  await collections.enterName('Rainy Day Rescues');
  await api.failNext('collections');
  await collections.submit();
  await expect(collections.failure).toBeVisible();
  await expect(collections.name).toHaveValue('Rainy Day Rescues');
  expect(api.collections.created).toEqual([]);
});

test('says when the list is loading, failed or empty (L2-325 criterion 9)', async ({
  api,
  shell,
  collections,
}) => {
  api.collections.rows = [];
  const release = await api.hold('collections');
  await shell.open('/collections');
  await expect(collections.text('Loading collections')).toBeAttached();
  release();
  await expect(collections.noneYet).toBeVisible();
  await expect(collections.text('Make a themed set of events with its own page.')).toBeVisible();
  await expect(collections.create).toHaveCount(2);
  await collections.checkAccessibility();
  await api.failNext('collections');
  await collections.reload();
  await expect(collections.alert).toContainText('Couldn’t load collections');
  await collections.act('Try again');
  await expect(collections.noneYet).toBeVisible();
  await shell.open('/collections/00000000-0000-4000-8000-000000000007');
  await expect(collections.main).toContainText('This collection doesn’t exist any more');
});

for (const width of [320, 390, 767]) {
  test(`keeps five tabs in reach, with the rest under More at ${width}px (L2-325 criterion 2)`, async ({
    shell,
    collections,
  }) => {
    await shell.open('/collections');
    await shell.fit(width);
    await expect(collections.visibleTabs).toHaveText([
      'Events',
      'Carousels',
      'Collections',
      'Home page',
      'More',
    ]);
    for (const tab of await collections.visibleTabs.all()) {
      const box = (await tab.boundingBox())!;
      expect(Math.min(box.width, box.height)).toBeGreaterThanOrEqual(44);
      await expect(tab).toBeInViewport({ ratio: 1 });
      // L2-343 criterion 2: the label stays readable.
      expect(await collections.labelSize(tab)).toBeGreaterThanOrEqual(12);
    }
    expect(new Set(await collections.tabIcons()).size).toBe(1);
    await collections.openMore();
    await expect(collections.moreLinks).toHaveText(['Sources', 'Tags', 'Restaurants', 'Admins']);
    await expect(collections.moreMenu).toBeInViewport({ ratio: 1 });
    await collections.checkAccessibility();
    await collections.escape();
    await expect(collections.moreMenu).toBeHidden();
    await expect(collections.moreTab).toBeFocused();
    await collections.openMore();
    await shell.navigate('Admins');
    await expect(shell.title).toHaveText('Admins');
    await expect(collections.moreMenu).toBeHidden();
    await expect(collections.moreTab).toHaveClass(/active/);
  });
}

test('lists eight destinations beside the page from 768px (L2-325 criterion 1, L2-387 criterion 1, L2-395 criterion 1)', async ({
  shell,
}) => {
  await shell.open('/collections');
  await shell.fit(768);
  await expect(shell.destinations).toHaveText([
    'Events',
    'Sources',
    'Carousels',
    'Collections',
    'Tags',
    'Restaurants',
    'Home page',
    'Admins',
  ]);
});

for (const [width, find] of [
  [390, 350],
  [1280, 256],
] as const) {
  test(`gives the search ${find}px at ${width}px`, async ({ shell, collections }) => {
    await shell.open('/collections');
    await shell.fit(width);
    await expect.poll(async () => (await collections.search.boundingBox())?.width).toBe(find);
  });
}

test('keeps the three actions of a row on one line of a phone', async ({ shell, collections }) => {
  await shell.open('/collections');
  await shell.fit(390);
  const actions = collections.actions('Summer by the Water');
  await expect(actions).toHaveCount(3);
  const tops = await actions.evaluateAll((all) => all.map((x) => x.getBoundingClientRect().top));
  expect(new Set(tops).size).toBe(1);
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`fits ${width}px in ${appearance.name} (L2-343 criteria 1, 7 and 8)`, async ({
      shell,
      collections,
    }) => {
      await collections.view({ width, height: 840 }, appearance);
      await shell.open('/collections');
      await expect(collections.names).toHaveCount(3);
      await collections.fit(width);
      await collections.checkAccessibility();
      expect(await collections.smallTargets()).toEqual([]);
    });
  }
}

test('stays out of sight while collections are switched off', async ({ api, shell }) => {
  api.session.collections = false;
  await shell.open('/collections');
  await shell.expectPath('/events');
  await expect(shell.destinations).toHaveText([
    'Events',
    'Sources',
    'Carousels',
    'Home page',
    'Admins',
  ]);
  expect(api.requests).not.toContain('GET /api/admin/collections');
});

test('chooses which published collection leads the Collections page, and goes back to the newest (L2-384 criterion 8)', async ({
  api,
  shell,
  collections,
}) => {
  await shell.open('/collections');
  const published = sampleCollections().filter((row) => row.status === 'published');
  await expect(collections.featuredOptions).toHaveCount(published.length + 1);
  await collections.featuredChoice.selectOption({ label: published[0].name });
  await expect(collections.featuredNote).toHaveText('Now leads the Collections page.');
  expect(api.collections.featuredSent).toEqual([published[0].slug]);
  await collections.featuredChoice.selectOption({ label: 'The newest one' });
  await expect(collections.featuredNote).toHaveText('The newest collection leads the page.');
  expect(api.collections.featuredSent).toEqual([published[0].slug, null]);
});

test('puts the other published collections in order after the lead (L2-384 criterion 8)', async ({
  api,
  shell,
  collections,
}) => {
  api.collections.rows = sampleCollections()
    .slice(0, 3)
    .map((row) => ({ ...row, status: 'published' as const }));
  const [first, second, third] = api.collections.rows;
  await shell.open('/collections');
  await expect(collections.orderList).toHaveCount(3);
  await collections.moveOther(second.name, 'up');
  await expect
    .poll(() => api.collections.orderSent.at(-1))
    .toEqual([second.slug, first.slug, third.slug]);
  await expect(collections.orderList.first()).toContainText(second.name);
  await collections.moveOther(third.name, 'up');
  await expect
    .poll(() => api.collections.orderSent.at(-1))
    .toEqual([second.slug, third.slug, first.slug]);
});
