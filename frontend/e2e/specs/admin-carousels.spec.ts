// Acceptance Test
// Traces to: L2-114, L2-143, L2-144, L2-145, L2-150
// Description: Reach every carousel route and save and revisit each kind of draft.
import { expect, test } from '../fixtures/admin';

test('guards every carousel deep link before making private requests', async ({
  api,
  shell,
  signIn,
}) => {
  api.session.me = null;
  for (const path of ['/carousels', '/carousels/new', '/carousels/unknown']) {
    await shell.open(path);
    await signIn.expectPath('/sign-in');
    await expect(shell.navigation).toHaveCount(0);
  }
  expect(api.privateRequests).toEqual([]);
});

test('reserved API paths cannot open an editor or request the event picker', async ({
  api,
  shell,
}) => {
  for (const path of ['events', 'PREVIEW']) {
    await shell.open('/carousels/' + path);
    await expect(shell.title).toHaveText('Carousel unavailable');
    await expect(shell.current).toHaveText('Carousels');
  }
  expect(api.privateRequests).toEqual([]);
});

test('retries list and editor failures and links back from a missing draft', async ({
  api,
  shell,
  carousels,
}) => {
  await api.failNext('carousels');
  await shell.open('/carousels');
  await expect(carousels.alert).toContainText('Couldn’t load carousels');
  await carousels.act('Try again');
  await expect(carousels.heading('No carousels yet')).toBeVisible();
  const gone = '/carousels/00000000-0000-0000-0000-000000000099';
  await api.failNext(gone.slice(1));
  await shell.open(gone);
  await carousels.act('Try again');
  await expect(shell.current).toHaveText('Carousels');
  await expect(carousels.title).toHaveText('Carousel unavailable');
  await carousels.returnToList();
  await expect(carousels.create).toBeVisible();
});

test('an editor can filter drafts and recover from a failed save and stale changes', async ({
  api,
  shell,
  carousels,
}) => {
  api.session.me = api.members[1];
  await shell.open('/carousels/new');
  await carousels.rename('Park days');
  await api.failNext('carousels');
  await carousels.saveNew();
  await expect(carousels.name).toHaveValue('Park days');
  await carousels.act('Retry');
  await expect(shell.title).toHaveText('Park days');
  await shell.navigate('Carousels');
  await carousels.filter('Live');
  await expect(carousels.heading('No live carousels')).toBeVisible();
  await carousels.filter('Drafts');
  await expect(carousels.rows).toContainText(['Needs 3 events']);
  await carousels.edit('Park days');
  await carousels.rename('Forest days');
  const conflict = 'Tom Okafor changed this carousel 2 minutes ago.';
  await api.failNext('carousels/' + api.drafts[0].id, 409, conflict);
  await carousels.save();
  await expect(carousels.main).toContainText(conflict);
  await expect(carousels.name).toHaveValue('Forest days');
  await carousels.act('Reload');
  await expect(carousels.name).toHaveValue('Park days');
});

test('keeps or discards edits on Back and voluntary sign-out, but expires immediately', async ({
  api,
  shell,
  signIn,
  carousels,
}) => {
  await shell.open('/carousels');
  await carousels.start();
  await carousels.rename('Keep this');
  await shell.goBack();
  await carousels.act('Keep editing');
  await shell.expectPath('/carousels/new');
  await expect(carousels.name).toHaveValue('Keep this');
  await shell.goBack();
  await carousels.act('Discard changes');
  await shell.expectPath('/carousels');
  await shell.goForward();
  await expect(carousels.name).toHaveValue('');
  await carousels.rename('A second draft');
  await shell.openAccount();
  await shell.signOut();
  await carousels.act('Keep editing');
  await expect(carousels.name).toHaveValue('A second draft');
  expect(api.requests).not.toContain('POST /api/admin/sign-out');
  api.session.me = null;
  await carousels.saveNew();
  await signIn.expectPath('/sign-in?state=expired');
  await expect(shell.navigation).toHaveCount(0);
  await expect(carousels.name).toHaveCount(0);
});

test('a failed sign-out after confirming discard keeps the draft and exposes a retry', async ({
  api,
  shell,
  carousels,
  signIn,
}) => {
  await shell.open('/carousels/new');
  await carousels.rename('My local outing');
  await api.failNext('sign-out');
  await shell.openAccount();
  await shell.signOut();
  await carousels.act('Discard changes');
  await expect(shell.alert).toContainText('Couldn’t sign out');
  await expect(carousels.name).toHaveValue('My local outing');
  await shell.signOut();
  await carousels.act('Discard changes');
  await signIn.expectPath('/sign-in?state=signed-out');
  await shell.goBack();
  await expect(shell.navigation).toHaveCount(0);
});

test('shows validation together and blocks incomplete personal templates', async ({
  api,
  shell,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await carousels.dates('2027-01-02', '2027-01-01');
  await carousels.saveNew();
  await expect(carousels.summary).toBeFocused();
  await expect(carousels.main).toContainText('Give the carousel a title.');
  await expect(carousels.main).toContainText('“Show until” must be on or after “Show from”.');
  await carousels.dates('', '');
  await carousels.choose('Personal');
  await carousels.setSignal('Something you saved');
  await carousels.rename('Because you saved');
  await carousels.saveNew();
  await expect(carousels.main).toContainText('The title must use {saved}.');
  await carousels.setSignal('A night out');
  await carousels.rename('Two tickets');
  await carousels.saveNew();
  await expect(carousels.main).toContainText('The note must use {when}.');
  expect(api.requests).not.toContain('POST /api/admin/carousels');
  await carousels.annotate('Sitter booked {when}');
  await carousels.saveNew();
  await expect(shell.title).toHaveText('Two tickets');
});

test('adds published events in selection order across search and retry, then reorders and removes', async ({
  api,
  shell,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await expect(carousels.event('Seashore safari')).toBeVisible();
  await expect(carousels.event('Storytime')).toHaveCount(0);
  await carousels.tick('Family print workshop');
  await api.failNext('carousels/events*');
  await carousels.find('Sea Life');
  await carousels.act('Try again');
  await carousels.tick('Seashore safari');
  await carousels.find('nonesuch');
  await expect(carousels.picker).toContainText('No events match “nonesuch”');
  await carousels.act('Clear search');
  await expect(carousels.event('Family print workshop')).toBeChecked();
  await carousels.apply(2);
  await expect(carousels.picks.first()).toBeFocused();
  await expect(carousels.selectedTitles).toHaveText(['Family print workshop', 'Seashore safari']);
  await carousels.act('Move up: Seashore safari');
  await expect(carousels.selectedTitles).toHaveText(['Seashore safari', 'Family print workshop']);
  await carousels.act('Remove Family print workshop');
  await carousels.openPicker();
  await expect(carousels.event('Seashore safari')).toBeDisabled();
  await carousels.tick('Family print workshop');
  await carousels.escape();
  await expect(carousels.add).toBeFocused();
  await expect(carousels.selectedTitles).toHaveText(['Seashore safari']);
});

test('limits hand-picked carousels to 30 events and cancels a pending addition', async ({
  api,
  shell,
  carousels,
}) => {
  const sample = api.data.events[0];
  api.data.events = Array.from({ length: 31 }, (_, i) => ({
    ...sample,
    id: 'event-' + i,
    title: 'Session ' + String(i + 1).padStart(2, '0'),
  }));
  await shell.open('/carousels/new');
  await carousels.openPicker();
  await expect(carousels.button('Use these events')).toBeDisabled();
  // A catalogue holds thousands of events, so the picker lists them a page at a time.
  await expect(carousels.options).toHaveCount(30);
  await carousels.act('Show more events');
  await expect(carousels.options).toHaveCount(31);
  await expect(carousels.button('Show more events')).toHaveCount(0);
  for (const event of api.data.events) await carousels.tick(event.title);
  await expect(carousels.alert).toContainText('A carousel holds up to 30 events.');
  await expect(carousels.event('Session 31')).not.toBeChecked();
  await carousels.apply(30);
  await expect(carousels.picks).toHaveCount(30);
  await carousels.act('Remove Session 01');
  await carousels.openPicker();
  await carousels.act('Show more events');
  await carousels.tick('Session 31');
  await carousels.act('Cancel');
  await expect(carousels.add).toBeFocused();
  await expect(carousels.picks).toHaveCount(29);
});

for (const kind of ['Hand-picked', 'Automatic', 'Personal']) {
  test(`creates, edits and reopens a draft through history (${kind})`, async ({
    shell,
    carousels,
  }) => {
    await shell.open('/carousels');
    await expect(shell.title).toHaveText('Carousels');
    await carousels.start();
    await shell.expectPath('/carousels/new');
    await expect(shell.current).toHaveText('Carousels');
    await carousels.choose(kind);
    if (kind === 'Automatic') await carousels.setRule('Free');
    if (kind === 'Personal') await carousels.setSignal('Good fits');
    if (kind === 'Hand-picked') {
      await carousels.openPicker();
      await carousels.tick('Seashore safari');
      await carousels.apply(1);
      await expect(carousels.preview).toContainText('Seashore safari');
    }
    await carousels.rename('Local favourites');
    await carousels.saveNew();
    await expect(shell.title).toHaveText('Local favourites');
    await expect(shell.current).toHaveText('Carousels');
    await carousels.rename('Our favourites');
    await carousels.save();
    await expect(shell.title).toHaveText('Our favourites');
    await shell.reload();
    await expect(carousels.name).toHaveValue('Our favourites');
    await shell.navigate('Admins');
    await expect(shell.title).toHaveText('Admins');
    await shell.goBack();
    await expect(shell.title).toHaveText('Our favourites');
    await expect(shell.current).toHaveText('Carousels');
    await expect(shell.title).toBeFocused();
    await shell.goForward();
    await expect(shell.current).toHaveText('Admins');
    await shell.navigate('Carousels');
    await carousels.edit('Our favourites');
    await expect(carousels.name).toHaveValue('Our favourites');
  });
}

test('explains each kind, and names it again once it is saved', async ({
  api,
  shell,
  carousels,
}) => {
  await shell.open('/carousels/new');
  await expect(carousels.option('Automatic')).toHaveAccessibleName(
    'Automatic A rule fills it from the catalogue every day.',
  );
  await expect(carousels.actions).toHaveText(['Save draft', 'Publish']);
  await expect(carousels.main).toContainText(
    'Add events yourself, or let AI find ones that fit the title.',
  );

  const picked = api.carousel('By the sea', ['seashore', 'print', 'farm']);
  picked.status = 'draft';
  api.carousel('Rainy days', []);
  await shell.open('/carousels/' + picked.id);
  await expect(carousels.subtitle).toHaveText(/^\s*Position 1 of 2 ·\s+Hand-picked\s*$/);
  await expect(carousels.kind).toHaveText(
    'Hand-picked You choose the events and their order. AI can suggest more.',
  );
  await expect(carousels.kinds).toHaveCount(0);
  await expect(carousels.actions).toHaveText(['Delete', 'Save changes', 'Publish']);
  await expect(carousels.saved).toHaveText('All changes saved');
  await carousels.rename('By the water');
  await expect(carousels.saved).toHaveText('Unsaved changes');
});

test('a live carousel can be paused, and its history reads as sentences', async ({
  api,
  shell,
  carousels,
}) => {
  const saved = api.carousel('By the sea', ['seashore', 'print', 'farm']);
  saved.status = 'live';
  saved.history = [
    'Published',
    'Moved to position 2',
    'Title, Show up to, 1 event added, 2 events removed',
    'Event order',
    'Draft created',
  ].map((summary) => ({ summary, actor: 'Priya Shah', at: new Date().toISOString() }));
  await shell.open('/carousels/' + saved.id);
  await expect(carousels.actions).toHaveText(['Delete', 'Pause', 'Save changes']);
  await expect(carousels.history).toContainText([
    'Priya Shah published it · just now',
    'Priya Shah moved it to position 2',
    'Priya Shah changed the title and the number of events, added 1 event and removed 2 events',
    'Priya Shah changed the event order',
    'Priya Shah created it',
  ]);
});
