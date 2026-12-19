// Acceptance Test
// Traces to: L2-407, L2-408, L2-409
// Description: An editor switches Admin Events to Swipe, goes through the events one card at a time by button, key and drag, tags with a right swipe and undoes it.
import { expect, test } from '../fixtures/admin-films';
import { appearances } from '../fixtures/reflow';

const SITE = 'https://sealife.example/rock-pools';

test.beforeEach(({ api }) => {
  const [first, , , story] = api.data.events;
  // The first event's listing gives the organiser's site; the others give none (L2-407).
  first.url = SITE;
  Object.assign(api.data, {
    today: '2026-06-13',
    activities: [],
    facts: Object.fromEntries(
      api.data.events.map(({ id }) => [id, { activity: [], startTime: '10:00', price: 0 }]),
    ),
  });
  api.tags = {
    ['event/' + first.id]: ['18+'],
    ['event/' + story.id]: ['Rainy day'],
    'restaurant/1': ['Date Night', 'Rainy day'],
    'restaurant/2': ['Date Night', 'Rainy day'],
    'restaurant/3': ['Date Night'],
  };
  api.tagStyles = { 'date night': { colour: 'rose', meaning: 'An evening for two' } };
});

test('switches the Events page to Swipe and shows one event as a card (L2-407)', async ({
  api,
  swipe,
}) => {
  const [first] = api.data.events;
  await swipe.open('/events');
  // List is chosen at first, and the arrow keys move between the two views.
  await expect(swipe.viewChoice('List')).toBeChecked();
  await expect(swipe.deck).toHaveCount(0);
  await swipe.viewChoice('List').focus();
  await swipe.keyHere('ArrowRight');
  await expect(swipe.viewChoice('Swipe')).toBeChecked();
  await expect(swipe.deck).toBeVisible();
  await expect(swipe.events).toHaveCount(0);
  await expect.poll(() => swipe.address()).toBe('?view=swipe');

  // One card: picture, title, date and time, venue, tags, publication and Details.
  await expect(swipe.card).toHaveCount(1);
  await expect(swipe.cardTitle).toHaveText(first.title);
  await expect(swipe.picture).toHaveAttribute('src', '/api/admin/photos/s1');
  await expect(swipe.lines).toHaveText(['Sat 13 Jun · 10:00 AM – 11:00 AM', 'Hove Lagoon']);
  await expect(swipe.cardTags).toHaveText('18+');
  await expect(swipe.standing).toHaveText('Published');
  await expect(swipe.details).toHaveAttribute('href', '/events/seashore/details');
  // The next two wait behind it, and are not read out.
  await expect(swipe.behind).toHaveCount(2);
  await expect(swipe.behind.first()).toHaveAttribute('aria-hidden', 'true');
  await expect(swipe.progress).toHaveText('1 of 5');
  await expect(swipe.bar).toHaveAttribute('aria-valuenow', '0');
  await expect(swipe.tally).toHaveText('0 tagged · 0 skipped');

  // A reload or a shared link opens Swipe.
  await swipe.reload();
  await expect(swipe.viewChoice('Swipe')).toBeChecked();
  await expect(swipe.cardTitle).toHaveText(first.title);
  await swipe.show('List');
  await expect(swipe.events).toHaveCount(5);
  await expect.poll(() => swipe.address()).toBe('');
});

test('the deck holds the events the list shows, in its order (L2-407)', async ({ api, swipe }) => {
  const [first, , lanterns, story, farm] = api.data.events;
  await swipe.open('/events');
  await swipe.searchFor('time');
  await expect(swipe.events).toHaveCount(2);
  const list = swipe.countListReads();
  await swipe.show('Swipe');
  await expect(swipe.progress).toHaveText('1 of 2');
  await expect(swipe.cardTitle).toHaveText(story.title);
  await expect(swipe.standing).toHaveText('Draft');
  await expect(swipe.behind).toHaveCount(1);
  await swipe.act('Skip ' + story.title);
  await expect(swipe.cardTitle).toHaveText(farm.title);
  await expect(swipe.progress).toHaveText('2 of 2');

  // A new search deals the deck again from its first event. A tab does too.
  await swipe.searchFor('');
  await expect(swipe.progress).toHaveText('1 of 5');
  await expect(swipe.tally).toHaveText('0 tagged · 0 skipped');
  await swipe.selectTab('Needs images');
  await expect(swipe.progress).toHaveText('1 of 3');
  await expect(swipe.cardTitle).toHaveText(first.title);
  await swipe.act('Skip ' + first.title);
  await expect(swipe.cardTitle).toHaveText(lanterns.title);
  await expect(swipe.noPicture).toBeVisible();
  await expect(swipe.noTags).toBeVisible();
  expect(list.reads).toBe(0);
});

test('a right swipe adds the picked tags, saves and shows the next event (L2-408)', async ({
  api,
  swipe,
}) => {
  const [first, print] = api.data.events;
  await swipe.open('/events?view=swipe');
  // Every tag in use, most used first, none pressed.
  await expect(swipe.picks).toHaveText(['Date Night', 'Rainy day', '18+']);
  await expect(swipe.saying).toHaveText('Pick tags to add with a right swipe');
  await expect(swipe.tag).toHaveAccessibleName('Next event');
  await swipe.choose('Date Night', 'Rainy day');
  await expect(swipe.pick('Date Night')).toHaveAttribute('aria-pressed', 'true');
  await expect(swipe.pick('18+')).toHaveAttribute('aria-pressed', 'false');
  await expect(swipe.saying).toHaveText('Swipe right adds Date Night, Rainy day');
  await expect(swipe.tag).toHaveAccessibleName(
    `Tag 2 tags on ${first.title}: Date Night, Rainy day`,
  );
  await expect(swipe.tag).toContainText('Tag 2 tags');

  await swipe.swipeRight();
  await expect(swipe.message).toHaveText('Tagged Date Night, Rainy day');
  await expect(swipe.cardTitle).toHaveText(print.title);
  await expect(swipe.progress).toHaveText('2 of 5');
  await expect(swipe.tally).toHaveText('1 tagged · 0 skipped');
  // The tags it had stay.
  expect(api.tags['event/' + first.id]).toEqual(['18+', 'Date Night', 'Rainy day']);

  // The row in the List view shows them, and the Tags filter finds the event at once.
  const list = swipe.countListReads();
  await swipe.show('List');
  await expect(swipe.shown(swipe.events.filter({ hasText: first.title }))).toContainText(
    'Date Night',
  );
  await swipe.showFilters();
  await swipe.tags.need('Date Night');
  await expect(swipe.events).toHaveCount(1);
  expect(list.reads).toBe(0);
  // The picked tags are still picked back in Swipe.
  await swipe.show('Swipe');
  await expect(swipe.pick('Rainy day')).toHaveAttribute('aria-pressed', 'true');
});

test('a right swipe with no tags only moves on, and a left swipe changes nothing (L2-408)', async ({
  api,
  swipe,
}) => {
  const [first, print, lanterns] = api.data.events;
  await swipe.open('/events?view=swipe');
  await swipe.swipeRight();
  await expect(swipe.cardTitle).toHaveText(print.title);
  await expect(swipe.saying).toHaveText('Pick tags first. A right swipe only moves on.');
  await expect(swipe.tally).toHaveText('0 tagged · 0 skipped');

  await swipe.choose('18+');
  await swipe.act('Skip ' + print.title);
  await expect(swipe.cardTitle).toHaveText(lanterns.title);
  await expect(swipe.tally).toHaveText('0 tagged · 1 skipped');
  expect(api.tagsSent).toEqual([]);
  expect(api.tags['event/' + first.id]).toEqual(['18+']);
});

test('says so when the event already carries every picked tag (L2-408)', async ({ api, swipe }) => {
  await swipe.open('/events?view=swipe');
  await swipe.choose('18+');
  await swipe.swipeRight();
  await expect(swipe.message).toHaveText('Already tagged 18+');
  await expect(swipe.cardTitle).toHaveText(api.data.events[1].title);
  expect(api.tagsSent).toEqual([]);
});

test('Undo goes back one event and removes only what that swipe added (L2-408)', async ({
  api,
  swipe,
}) => {
  const [first, print] = api.data.events;
  await swipe.open('/events?view=swipe');
  await expect(swipe.undoLast).toBeDisabled();
  await swipe.choose('Date Night', '18+');
  await swipe.swipeRight();
  await expect(swipe.cardTitle).toHaveText(print.title);
  expect(api.tags['event/' + first.id]).toEqual(['18+', 'Date Night']);

  // Undo is offered in the message and under the card.
  await swipe.undoFromMessage();
  await expect(swipe.cardTitle).toHaveText(first.title);
  await expect(swipe.message).toHaveText('Removed Date Night');
  await expect(swipe.cardTags).toHaveText('18+');
  await expect(swipe.progress).toHaveText('1 of 5');
  await expect(swipe.tally).toHaveText('0 tagged · 0 skipped');
  expect(api.tags['event/' + first.id]).toEqual(['18+']);

  // Undoing a skip only goes back.
  await swipe.act('Skip ' + first.title);
  const sent = api.tagsSent.length;
  await swipe.undo();
  await expect(swipe.cardTitle).toHaveText(first.title);
  expect(api.tagsSent).toHaveLength(sent);
});

test('keeps the card and the tags when a save fails, and tries again (L2-408)', async ({
  api,
  swipe,
}) => {
  const [first, print] = api.data.events;
  await swipe.open('/events?view=swipe');
  await swipe.choose('Rainy day');
  api.tagsFail = true;
  await swipe.swipeRight();
  await expect(swipe.problem).toHaveText('Tags weren’t saved. Try again.');
  await expect(swipe.cardTitle).toHaveText(first.title);
  await expect(swipe.cardTags).toHaveText('18+');
  await expect(swipe.progress).toHaveText('1 of 5');
  await expect(swipe.tally).toHaveText('0 tagged · 0 skipped');
  expect(api.tags['event/' + first.id]).toEqual(['18+']);

  await swipe.swipeRight();
  await expect(swipe.message).toHaveText('Tagged Rainy day');
  await expect(swipe.problem).toHaveCount(0);
  await expect(swipe.cardTitle).toHaveText(print.title);

  // An undo that fails leaves the deck where it is.
  api.tagsFail = true;
  await swipe.undo();
  await expect(swipe.problem).toHaveText('Couldn’t undo. Try again.');
  await expect(swipe.cardTitle).toHaveText(print.title);
  expect(api.tags['event/' + first.id]).toEqual(['18+', 'Rainy day']);
});

test('tagging does not reorder the deck or take a card out of it (L2-407)', async ({
  api,
  swipe,
}) => {
  const [first, print] = api.data.events;
  await swipe.open('/events');
  // Only events without "Rainy day" match, and the first is about to gain it.
  await swipe.showFilters();
  await swipe.tags.leaveOut('Rainy day');
  await expect(swipe.events).toHaveCount(4);
  await swipe.show('Swipe');
  await expect(swipe.progress).toHaveText('1 of 4');
  await swipe.choose('Rainy day');
  await expect(swipe.tag).toHaveAccessibleName(`Tag Rainy day on ${first.title}`);
  await swipe.swipeRight();
  await expect(swipe.message).toHaveText('Tagged Rainy day');
  await expect(swipe.progress).toHaveText('2 of 4');
  await expect(swipe.cardTitle).toHaveText(print.title);
  await swipe.undo();
  await expect(swipe.cardTitle).toHaveText(first.title);
  await expect(swipe.progress).toHaveText('1 of 4');
});

test('a new tag joins the bar, pressed, and a broken one says why (L2-408)', async ({
  api,
  swipe,
}) => {
  const [first] = api.data.events;
  await swipe.open('/events?view=swipe');
  await swipe.addTag('  Sitter   needed ');
  await expect(swipe.pick('Sitter needed')).toHaveAttribute('aria-pressed', 'true');
  await expect(swipe.newTag).toHaveValue('');
  // Text that matches a tag in use presses that tag, in its stored spelling.
  await swipe.addTag('rainy DAY');
  await expect(swipe.pick('Rainy day')).toHaveAttribute('aria-pressed', 'true');
  await expect(swipe.picks).toHaveCount(4);
  await swipe.addTag('one, two');
  await expect(swipe.newTagProblem).toHaveText('A tag can’t contain a comma or a line break.');
  await expect(swipe.picks).toHaveCount(4);

  await swipe.swipeRight();
  await expect(swipe.message).toHaveText('Tagged Rainy day, Sitter needed');
  expect(api.tags['event/' + first.id]).toEqual(['18+', 'Rainy day', 'Sitter needed']);
  await swipe.act('Clear tags');
  await expect(swipe.saying).toHaveText('Pick tags to add with a right swipe');
});

test('the keys skip, tag and undo, and stand down in a field (L2-409)', async ({ api, swipe }) => {
  const titles = api.data.events.map((event) => event.title);
  await swipe.open('/events?view=swipe');
  await expect(swipe.cardTitle).toHaveText(titles[0]);
  await expect(swipe.skip).toContainText('<');
  await expect(swipe.tag).toContainText('>');
  await expect(swipe.keysLine).toContainText('undoes');

  for (const [key, title] of [
    ['<', titles[1]],
    [',', titles[2]],
    ['ArrowLeft', titles[3]],
  ] as const) {
    await swipe.key(key);
    await expect(swipe.cardTitle).toHaveText(title);
  }
  await expect(swipe.tally).toHaveText('0 tagged · 3 skipped');
  for (const title of [titles[2], titles[1], titles[0]]) {
    await swipe.key('u');
    await expect(swipe.cardTitle).toHaveText(title);
  }
  await swipe.choose('Rainy day');
  for (const [key, title] of [
    ['>', titles[1]],
    ['.', titles[2]],
    ['ArrowRight', titles[3]],
  ] as const) {
    await swipe.key(key);
    await expect(swipe.cardTitle).toHaveText(title);
  }
  await expect(swipe.tally).toHaveText('3 tagged · 0 skipped');
  await swipe.key('U');
  await expect(swipe.cardTitle).toHaveText(titles[2]);

  // In a text box, on the View switch and on a tab, the keys belong to that control.
  await swipe.newTag.focus();
  for (const key of ['<', '>', ',', '.', 'u', 'ArrowLeft', 'ArrowRight']) await swipe.keyHere(key);
  await expect(swipe.newTag).toHaveValue('<>,.u');
  await swipe.tab('All').focus();
  await swipe.keyHere('.');
  await swipe.viewChoice('Swipe').focus();
  await swipe.keyHere('u');
  // A key with Ctrl held is the browser's.
  await swipe.key('Control+.');
  await expect(swipe.cardTitle).toHaveText(titles[2]);
  await expect(swipe.tally).toHaveText('2 tagged · 0 skipped');
});

test('a drag past the distance swipes, and a short one springs back (L2-409)', async ({
  api,
  swipe,
}) => {
  const [first, print, lanterns] = api.data.events;
  await swipe.view({ width: 1280, height: 900 }, appearances[0]);
  await swipe.open('/events?view=swipe');
  await swipe.choose('Date Night', 'Rainy day');

  let drag = await swipe.drag(60);
  await expect(swipe.stamps.filter({ hasText: '+ 2 tags' })).toBeVisible();
  await drag.release();
  await expect(swipe.cardTitle).toHaveText(first.title);
  expect(api.tagsSent).toEqual([]);

  drag = await swipe.drag(180);
  await drag.release();
  await expect(swipe.cardTitle).toHaveText(print.title);
  await expect(swipe.message).toHaveText('Tagged Date Night, Rainy day');

  drag = await swipe.drag(-180);
  await expect(swipe.stamps.filter({ hasText: 'Skip' })).toBeVisible();
  await drag.release();
  await expect(swipe.cardTitle).toHaveText(lanterns.title);
  await expect(swipe.tally).toHaveText('1 tagged · 1 skipped');

  // A flick swipes short of the distance.
  await swipe.flick(-50);
  await expect(swipe.tally).toHaveText('1 tagged · 2 skipped');
});

test('ends the round after the last event (L2-407)', async ({ api, swipe }) => {
  const [, , , story, farm] = api.data.events;
  await swipe.open('/events?view=swipe&q=time');
  await expect(swipe.cardTitle).toHaveText(story.title);
  await swipe.choose('18+');
  await swipe.key('>');
  await expect(swipe.cardTitle).toHaveText(farm.title);
  await swipe.key('<');
  await expect(swipe.end).toContainText('That’s all 2 events');
  await expect(swipe.end).toContainText('You tagged 1 and skipped 1 this round.');
  await expect(swipe.card).toHaveCount(0);
  await expect(swipe.skip).toHaveCount(0);
  await expect(swipe.progress).toHaveText('2 of 2');
  await expect(swipe.bar).toHaveAttribute('aria-valuenow', '100');

  await swipe.act('Undo last');
  await expect(swipe.cardTitle).toHaveText(farm.title);
  await swipe.key('<');
  await swipe.act('Start again');
  await expect(swipe.cardTitle).toHaveText(story.title);
  await expect(swipe.tally).toHaveText('0 tagged · 0 skipped');
  await swipe.key('<');
  await expect(swipe.cardTitle).toHaveText(farm.title);
  await swipe.key('<');
  await swipe.act('Back to list');
  await expect(swipe.viewChoice('List')).toBeChecked();
  await expect(swipe.events).toHaveCount(2);
});

test('comes back from an event’s details to the same card (L2-407)', async ({ api, swipe }) => {
  const [first, print] = api.data.events;
  await swipe.open('/events?view=swipe');
  await expect(swipe.cardTitle).toHaveText(first.title);
  await swipe.key('<');
  await expect(swipe.cardTitle).toHaveText(print.title);
  await swipe.openDetails();
  await swipe.expectPath('/events/print/details');
  await swipe.back();
  await expect(swipe.viewChoice('Swipe')).toBeChecked();
  await expect(swipe.cardTitle).toHaveText(print.title);
  await expect(swipe.progress).toHaveText('2 of 5');
});

test('the card links to the organiser’s site when the event has one (L2-407)', async ({
  api,
  swipe,
}) => {
  const [first, print] = api.data.events;
  await swipe.open('/events?view=swipe');
  await expect(swipe.cardTitle).toHaveText(first.title);
  await expect(swipe.site).toHaveAccessibleName(
    `Organiser site for ${first.title} (opens in a new tab)`,
  );
  await expect(swipe.site).toHaveAttribute('href', SITE);
  await expect(swipe.site).toHaveAttribute('target', '_blank');
  await expect(swipe.site).toHaveAttribute('rel', 'noopener noreferrer');
  // A press on the link is the link's: the card stays where it is.
  await swipe.openSite();
  await expect(swipe.cardTitle).toHaveText(first.title);
  await expect(swipe.progress).toHaveText('1 of 5');
  // An event with no link shows none.
  await swipe.key('<');
  await expect(swipe.cardTitle).toHaveText(print.title);
  await expect(swipe.site).toHaveCount(0);
  await expect(swipe.details).toBeVisible();
});

test('shows the list’s own states in Swipe (L2-407)', async ({ api, swipe }) => {
  // One blank card stands in for the deck while the list loads.
  const release = await api.hold('events');
  try {
    await swipe.open('/events?view=swipe');
    await expect(swipe.blank).toBeVisible();
    await expect(swipe.deck).toHaveCount(0);
  } finally {
    release();
  }
  await expect(swipe.cardTitle).toHaveText(api.data.events[0].title);
  await expect(swipe.blank).toHaveCount(0);

  await swipe.open('/events?view=swipe&q=zebra');
  await expect(swipe.heading('No events match “zebra”')).toBeVisible();
  await expect(swipe.deck).toHaveCount(0);
  await swipe.use('Clear search and filters');
  await expect(swipe.progress).toHaveText('1 of 5');

  await api.failNext('events');
  await swipe.reload();
  await expect(swipe.deck).toHaveCount(0);
  await swipe.use('Try again');
  await expect(swipe.cardTitle).toHaveText(api.data.events[0].title);
});

for (const [name, size] of [
  ['390 px', { width: 390, height: 844 }],
  ['1280 px', { width: 1280, height: 900 }],
] as const)
  for (const appearance of [appearances[0], appearances[2]])
    test(`Swipe fits at ${name} in the ${appearance.name} theme and passes the accessibility checks (L2-407)`, async ({
      swipe,
    }) => {
      await swipe.view(size, appearance);
      await swipe.open('/events?view=swipe');
      await swipe.choose('Date Night');
      await expect(swipe.cardTitle).toBeVisible();
      await swipe.fits();
      const card = await swipe.box(swipe.card);
      expect(card.width).toBeLessThanOrEqual(380);
      expect(card.x).toBeGreaterThanOrEqual(0);
      expect(card.x + card.width).toBeLessThanOrEqual(size.width);
      for (const control of [
        swipe.viewChoice('List'),
        swipe.viewChoice('Swipe'),
        swipe.pick('Date Night'),
        swipe.clearTags,
        swipe.newTag,
        swipe.addNewTag,
        swipe.details,
        swipe.skip,
        swipe.undoLast,
        swipe.tag,
      ])
        expect((await swipe.box(control)).height).toBeGreaterThanOrEqual(44);
      // "Add" stays on one line, so its button is no taller than the field beside it.
      const [field, add] = [await swipe.box(swipe.newTag), await swipe.box(swipe.addNewTag)];
      expect(add.height).toBe(field.height);
      await expect(swipe.addNewTag).toHaveCSS('white-space', 'nowrap');
      await swipe.checkAccessibility();
    });
