// Acceptance Test
// Traces to: L2-356, L2-085, L2-087, L2-089
// Description: An owner adds a source in four steps on a page of its own, and edits one on the same steps.
import { expect, preview, test } from '../fixtures/admin-add-source';
import { appearances } from '../fixtures/reflow';

const address = 'https://lido.example/events.ics';
const settings = {
  'Source name': 'Salt Bay Lido',
  Region: 'Toronto',
  Credit: 'Salt Bay Lido Trust',
  'Terms page': 'https://lido.example/terms',
};

test('an owner reads, previews, sets up and approves a source', async ({ wizard, publisher }) => {
  await wizard.open('/jobs/new');
  await expect(wizard.name).toHaveText('Add a source');
  await expect(wizard.navigation).toHaveCount(0);
  await expect(wizard.current).toContainText('Source address');
  await expect(wizard.step('Preview events')).toBeDisabled();
  await expect(wizard.button('Preview events')).toBeDisabled();
  await expect(wizard.films).toHaveAttribute('href', '/jobs/films');
  await wizard.read(address);
  await expect(wizard.found).toContainText('Found 24 events');
  await expect(wizard.found).toContainText('lido.example');
  await expect(wizard.found).toContainText('iCal feed');

  await wizard.choose('Preview events');
  await expect(wizard.question).toHaveText('Do these look right?');
  await expect(wizard.question).toBeFocused();
  await expect(wizard.cards).toHaveCount(6);
  await expect(wizard.cards.nth(0)).toContainText('Jun 14, 1:00 p.m.');
  await expect(wizard.cards.nth(0)).toContainText('Ages 0–16');
  await expect(wizard.cards.nth(0)).toContainText('$4.50');
  await expect(wizard.cards.nth(1)).toContainText('Free');
  await expect(wizard.cards.nth(2)).toContainText('No ages given');
  await expect(wizard.cards.nth(2)).toContainText('No price given');
  await expect(wizard.leftOut).toContainText('2 left out');

  await wizard.choose('Review settings');
  await expect(wizard.question).toHaveText('How should it be read?');
  await expect(wizard.row('Type of feed')).toContainText('Found');
  await expect(wizard.row('Time zone')).toContainText('Check');
  await expect(wizard.row('Time zone')).toContainText('Jun 14, 1:00 p.m.');
  await expect(wizard.row('Region')).toContainText('Needed');
  await expect(wizard.bar).toContainText('4 settings needed');
  await expect(wizard.button('Continue to approval')).toBeDisabled();
  await wizard.set(settings);
  await expect(wizard.row('Region')).toContainText('Filled');
  await expect(wizard.bar).toContainText('All settings filled');

  await wizard.set({ 'Time zone': 'America/Vancouver' });
  await expect(wizard.button('Continue to approval')).toBeDisabled();
  await wizard.choose('Check again');
  await expect(wizard.row('Time zone')).toContainText('Jun 14, 10:00 a.m.');
  await wizard.choose('Continue to approval');
  await expect(wizard.question).toHaveText('Approve Salt Bay Lido?');
  await expect(wizard.checks.first()).toContainText('24 events read');
  await expect(wizard.button('Approve and run now')).toBeDisabled();
  await wizard.allow();
  await wizard.choose('Approve for the next run');
  await wizard.expectPath('/jobs/sources/lido');
  expect(publisher.saved).toEqual(['approve Salt Bay Lido true']);
  expect(publisher.read).toEqual([address, address]);
});

test('a finished step leads back to it', async ({ wizard }) => {
  await wizard.open('/jobs/new');
  await wizard.read(address);
  await wizard.choose('Preview events');
  await wizard.choose('Review settings');
  await wizard.goTo('Source address');
  await expect(wizard.question).toHaveText('Where are the events?');
  await expect(wizard.address).toHaveValue(address);
  await expect(wizard.step('Preview events')).toBeEnabled();
  await wizard.closePage();
  await wizard.expectPath('/jobs');
});

test('a page that is not a feed offers the feeds it links to', async ({ wizard, publisher }) => {
  publisher.replies['https://lido.example/whats-on'] = {
    format: '',
    accepted: 0,
    rejected: 0,
    samples: [],
    links: [address],
    blocker: 'Needs a new adapter or a direct feed link',
  };
  await wizard.open('/jobs/new');
  await wizard.read('https://lido.example/whats-on');
  await expect(wizard.problem).toContainText('Needs a new adapter or a direct feed link');
  await wizard.choose('Read ' + address);
  await expect(wizard.found).toContainText('Found 24 events');
  expect(publisher.read).toEqual(['https://lido.example/whats-on', address]);
});

test('events without a place lead to the settings', async ({ wizard, publisher }) => {
  publisher.replies[address] = {
    accepted: 0,
    rejected: 24,
    samples: [],
    blocker: 'No usable events. Check dates and venue coordinates.',
  };
  await wizard.open('/jobs/new');
  await wizard.read(address);
  await expect(wizard.button('Preview events')).toBeDisabled();
  await wizard.choose('Set the venue');
  delete publisher.replies[address];
  await wizard.set({ ...settings, Venue: 'Salt Bay Lido', Latitude: '43.6', Longitude: '-79.3' });
  await wizard.choose('Check again');
  await expect(wizard.row('Type of feed')).toContainText('24 events');
  await wizard.choose('Continue to approval');
  await expect(wizard.question).toHaveText('Approve Salt Bay Lido?');
});

test('a source Oggio has already links to it', async ({ wizard, publisher }) => {
  publisher.replies[address] = { duplicate: 'lido' };
  await wizard.open('/jobs/new');
  await wizard.read(address);
  await expect(wizard.problem).toContainText('Oggio already has this source.');
  await expect(wizard.link('Open it')).toHaveAttribute('href', '/jobs/sources/lido');
});

test('editing starts on the settings, with the history', async ({ wizard, publisher }) => {
  await wizard.open('/jobs/sources/lido/edit');
  await expect(wizard.name).toHaveText('Edit Salt Bay Lido');
  await expect(wizard.current).toContainText('Review settings');
  await expect(wizard.button('Continue to approval')).toBeDisabled();
  await wizard.openHistory();
  await expect(wizard.versions).toHaveCount(2);
  await wizard.choose('Save draft and stop reading');
  await expect(wizard.said).toContainText('Saved as a draft');
  await wizard.choose('Restore the version before');
  await expect
    .poll(() => publisher.saved)
    .toEqual(['draft Salt Bay Lido false', 'rollback Salt Bay Lido false']);
});

test('an editor reads that only owners add sources', async ({ wizard, api }) => {
  api.session.me = api.members[1];
  await wizard.open('/jobs/new');
  await expect(wizard.main).toContainText('Only owners can add or edit a source.');
  await expect(wizard.address).toHaveCount(0);
});

for (const [width, columns] of [
  [320, 1],
  [390, 1],
  [768, 2],
  [1280, 3],
])
  test(`at ${width}px the steps fit and the events take ${columns} columns`, async ({ wizard }) => {
    await wizard.open('/jobs/new');
    await wizard.fit(width);
    await wizard.read(address);
    await wizard.checkAccessibility();
    await wizard.choose('Preview events');
    await expect(wizard.cards).toHaveCount(preview.samples.length);
    expect(await wizard.columns()).toBe(columns);
    await wizard.fit(width);
    const header = await wizard.box(wizard.header);
    const bar = await wizard.box(wizard.bar);
    expect([header.x, header.y, header.width]).toEqual([0, 0, width]);
    expect([bar.x, bar.width]).toEqual([0, width]);
    expect(bar.y + bar.height).toBeCloseTo(840);
    await wizard.choose('Review settings');
    await wizard.fit(width);
    await wizard.checkAccessibility();
    await wizard.set(settings);
    await wizard.choose('Continue to approval');
    await wizard.fit(width);
    await wizard.checkAccessibility();
  });

test('the steps pass the accessibility checks in dark', async ({ wizard }) => {
  await wizard.view({ width: 1280, height: 900 }, appearances[2]);
  await wizard.open('/jobs/new');
  await wizard.read(address);
  await wizard.choose('Preview events');
  await wizard.checkAccessibility();
  await wizard.choose('Review settings');
  await wizard.checkAccessibility();
});
