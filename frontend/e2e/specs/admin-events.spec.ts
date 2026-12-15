// Acceptance Test
// Traces to: L2-085, L2-088, L2-115, L2-117
// Description: Search, filter and select an eligible event for the home page.
import { expect, test } from '../fixtures/admin';
import { includeConcert, homeWrites } from '../fixtures/admin-events';

test('shows the original concert, upcoming listings, image health and publication state', async ({
  events,
  api,
}) => {
  includeConcert(api);
  await events.open();
  await expect(events.rows).toHaveCount(6);
  for (const width of [320, 390, 768, 991, 992, 1024, 1280, 1440]) {
    await events.fit(width);
    await expect(events.publication('Seashore safari', 'Published')).toHaveCount(1);
    await expect(events.publication('Feeding time', 'Published')).toHaveCount(1);
    await expect(events.publication('Storytime', 'Draft')).toHaveCount(1);
    await expect(events.publication('Storytime', 'Published')).toHaveCount(0);
    await expect(events.homeMarker('Seashore safari')).toBeVisible();
    await expect(events.homeMarker('Feeding time')).toHaveCount(0);
    await expect(events.row('Feeding time')).toContainText('1 missing alt text', {
      useInnerText: true,
    });
    await expect(events.actions('Seashore safari')).toBeInViewport({ ratio: 1 });
  }
  await events.checkAccessibility();
  await expect(events.text('6 events · 3 need image work')).toBeVisible();
  const concert = 'Charlie Brown Christmas';
  await expect(events.row(concert)).toContainText('Sat 19 Dec · Hugh’s Room Live, Toronto');
  await expect(events.cover(concert)).toHaveAttribute('src', '/images/charlie-brown-christmas.jpg');
  await expect(events.row(concert)).toContainText('1 image', { useInnerText: true });
  await expect(events.homeMarker(concert)).toHaveCount(0);
  await expect(events.homeMarker('Seashore safari')).toBeVisible();
  await expect(events.row('Seashore safari')).toContainText(
    /3\s+images.*1 missing alt text.*Published/s,
    { useInnerText: true },
  );
  await expect(events.row('Lantern parade')).toContainText('No images');
  await expect(events.cover('Lantern parade')).toHaveCount(0);
  await expect(events.row('Storytime')).toContainText('Draft');
  await events.openGallery(concert);
  await events.expectPath('/events/original/images');
  await expect(events.title).toHaveText(concert);
});

test('counts and combines filters with case-insensitive title, venue and organiser searches', async ({
  events,
}) => {
  await events.open();
  await expect(events.tab('All')).toHaveAccessibleName('All 5');
  await expect(events.tab('Needs images')).toHaveAccessibleName('Needs images 3');
  await expect(events.tab('Drafts')).toHaveAccessibleName('Drafts 1');
  for (const query of ['Print Workshop', ' HOVE museum ', 'Brighton museums']) {
    await events.search(query);
    await expect(events.rows).toHaveCount(1);
    await expect(events.rows).toContainText('Family print workshop');
  }
  await events.moveFrom('All', 'ArrowRight');
  await expect(events.tab('Needs images')).toBeFocused();
  await expect(events.tab('Needs images')).toHaveAttribute('aria-selected', 'true');
  await expect(events.heading('No events match “Brighton museums”')).toBeVisible();
  await expect(events.status).toHaveText('No events found');
  await events.clear();
  await expect(events.searchBox).toHaveValue('');
  await expect(events.tab('All')).toHaveAttribute('aria-selected', 'true');
  await events.select('Needs images');
  await expect(events.rows).toHaveCount(3);
  await expect(events.rows).toContainText(['Seashore safari', 'Lantern parade', 'Feeding time']);
  await events.moveFrom('Needs images', 'End');
  await expect(events.rows).toHaveCount(1);
  await expect(events.rows).toContainText('Storytime');
  await events.moveFrom('Drafts', 'ArrowRight');
  await expect(events.rows).toHaveCount(5);
});

test('distinguishes loading, retry, empty catalogue and a filter with no matches', async ({
  events,
  api,
}) => {
  const [first] = api.data.events.splice(0);
  await api.failNext('events');
  const release = await api.hold('events');
  try {
    await events.open();
    await expect(events.status).toContainText('Loading events');
    await expect(events.empty).toBeHidden();
  } finally {
    release();
  }
  await expect(events.alert).toContainText('Couldn’t load events');
  await events.retry();
  await expect(events.empty).toBeVisible();
  api.data.events = [first];
  await events.refresh();
  await expect(events.rows).toHaveCount(1);
  await events.select('Drafts');
  await expect(events.heading('No events match this filter')).toBeVisible();
  await expect(events.status).toHaveText('No events found');
  await events.clear();
  await expect(events.homeMarker(first.title)).toBeVisible();
});

test('loads a second batch of results and resets the limit when the query changes', async ({
  events,
  api,
}) => {
  api.data.events = Array.from({ length: 31 }, (_, i) => ({
    ...api.data.events[0],
    id: String(i),
    title: 'Event ' + (i + 1),
  }));
  await events.open();
  await expect(events.rows).toHaveCount(30);
  await events.loadMore();
  await expect(events.rows).toHaveCount(31);
  await expect(events.more).toBeHidden();
  await events.search('Event 31');
  await expect(events.rows).toHaveCount(1);
  await expect(events.row('Event 31')).toBeVisible();
  await events.search('');
  await expect(events.rows).toHaveCount(30);
  await expect(events.more).toBeVisible();
});

test('guards ineligible picks and opens the gallery with the keyboard menu', async ({
  events,
  api,
}) => {
  await events.open();
  for (const [title, reason] of [
    ['Seashore safari', 'Already on the home page'],
    ['Lantern parade', 'Needs a cover image'],
    ['Storytime', 'Draft — publish it first'],
    ['Feeding time', 'Cover needs alt text'],
  ]) {
    await events.keyboardMenu(title, 'last');
    await expect(events.feature).toBeFocused();
    await expect(events.feature).toBeDisabled();
    await expect(events.feature).toContainText(reason);
    await events.menuKey('Enter');
    await expect(events.confirmation).toBeHidden();
    await events.menuKey('Escape');
    await expect(events.actions(title)).toBeFocused();
  }
  await expect(events.menu).toBeHidden();
  await events.keyboardMenu('Lantern parade');
  await expect(events.manage).toBeFocused();
  await events.menuKey('End');
  await expect(events.feature).toBeFocused();
  await events.menuKey('ArrowDown');
  await expect(events.manage).toBeFocused();
  await events.menuKey('Enter');
  await events.expectPath('/events/lanterns/images');
  await expect(events.title).toHaveText('Lantern parade');
  expect(api.requests).not.toContain('PUT /api/admin/home');
});

test('previews the original concert in desktop and phone crops with its full listing', async ({
  home,
  api,
}) => {
  includeConcert(api);
  api.data.defaultId = 'original';
  await home.open();
  await expect(home.events).toBeVisible();
  await expect(home.liveChoice).toContainText('Charlie Brown Christmas');
  await expect(home.choice('Charlie Brown Christmas')).toBeChecked();
  await expect(home.text('3 ready')).toBeVisible();
  await expect(home.live).toBeVisible();
  await expect(home.familyLink).toHaveAttribute('href', 'https://oggio.ca/');
  await expect(home.familyLink).toHaveAttribute('target', '_blank');
  await expect(home.familyLink).toHaveAttribute('rel', /noopener/);
  for (const width of [320, 390, 768, 1280]) await home.fit(width);
  await home.checkAccessibility();
  for (const size of ['Desktop', 'Phone'] as const) {
    if (size === 'Phone') await home.switchPreview(size);
    await expect(home.radio(size)).toBeChecked();
    await expect(home.crop).toHaveCSS('aspect-ratio', size === 'Phone' ? '4 / 3' : '21 / 9');
    await expect(home.photo).toHaveAccessibleName('Jazz trio at Hugh’s Room Live');
    await expect(home.photo).toHaveCSS('object-fit', 'cover');
    await expect(home.previewTitle).toHaveText('Charlie Brown Christmas');
    await expect(home.date).toHaveText(/Sat\s*19/i);
    for (const detail of [
      'Today’s pick',
      '2:00 PM – 3:30 PM',
      'Hugh’s Room Live, Toronto',
      'From $16.37',
      'Find events',
    ]) {
      await expect(home.preview).toContainText(detail);
    }
  }
  await home.switchPreview('Desktop');
  await expect(home.radio('Desktop')).toBeChecked();
  await expect(home.publishButton).toBeHidden();
  expect(api.requests).not.toContain('PUT /api/admin/home');
});

test('retries the home picker after a failed load and distinguishes an empty catalogue', async ({
  home,
  api,
}) => {
  api.data.events = [];
  await api.failNext('events');
  const release = await api.hold('events');
  try {
    await home.open();
    await expect(home.status).toContainText('Loading events');
    await expect(home.publishButton).toBeHidden();
  } finally {
    release();
  }
  await expect(home.alert).toContainText('Couldn’t load events');
  await home.retry();
  await expect(home.preview).toContainText('Choose an event to see its preview');
  await expect(home.text('No events found.')).toBeVisible();
  await expect(home.text('0 ready')).toBeVisible();
  await expect(home.clearSearch).toBeHidden();
  await expect(home.publishButton).toBeHidden();
});

test('shows readiness reasons and links an ineligible candidate to its own gallery', async ({
  home,
  events,
  api,
}) => {
  api.data.events.push({
    ...api.data.events[1],
    id: 'unset',
    title: 'Family open studio',
    coverId: null,
  });
  await events.open();
  await expect(events.row('Family open studio')).toContainText('No cover');
  await home.open();
  await expect(home.text('2 ready')).toBeVisible();
  for (const [title, reason, id] of [
    ['Storytime', 'Draft — publish it first', 'story'],
    ['Feeding time', 'Cover needs alt text', 'farm'],
    ['Lantern parade', 'Needs a cover image', 'lanterns'],
    ['Family open studio', 'Needs a cover image', 'unset'],
  ]) {
    await expect(home.choice(title)).toBeDisabled();
    await expect(home.choice(title)).toHaveAccessibleName(title + ' ' + reason);
    await expect(home.fixLink(title)).toHaveAttribute('href', '/events/' + id + '/images');
  }
  await home.search('Arts Club');
  await expect(home.choices).toHaveCount(1);
  await home.fix('Lantern parade');
  await home.expectPath('/events/lanterns/images');
  await expect(home.title).toHaveText('Lantern parade');
  expect(api.requests).not.toContain('PUT /api/admin/home');
});

test('keeps a staged pick across search and pagination and discards it without publishing', async ({
  home,
  api,
}) => {
  const source = api.data.events[1];
  for (let i = 1; i <= 16; i++) {
    api.data.events.push({ ...source, id: 'class-' + i, title: 'Studio class ' + i });
  }
  await home.open();
  await expect(home.choices).toHaveCount(20);
  await home.loadMore();
  await expect(home.choices).toHaveCount(21);
  await expect(home.more).toBeHidden();
  await home.select('Studio class 16');
  await expect(home.previewTitle).toHaveText('Studio class 16');
  await expect(home.staged).toBeVisible();
  await expect(home.replacing).toContainText('Replacing Seashore safari');
  await expect(home.liveChoice).toContainText('Seashore safari');
  await home.search('nonexistent listing');
  await expect(home.status).toContainText('No events found');
  await expect(home.previewTitle).toHaveText('Studio class 16');
  await home.clear();
  await expect(home.choices).toHaveCount(20);
  for (const query of ['studio CLASS 16', ' Hove Museum ', 'brighton museums']) {
    await home.search(query);
    await expect(home.choice('Studio class 16')).toBeChecked();
  }
  await home.discard();
  await expect(home.live).toBeVisible();
  await expect(home.previewTitle).toHaveText('Seashore safari');
  await expect(home.publishButton).toBeHidden();
  await home.search('');
  await expect(home.choice('Seashore safari')).toBeChecked();
  expect(api.requests).not.toContain('PUT /api/admin/home');
});

for (const entry of ['Events', 'Home page'] as const) {
  test(
    entry + ' confirms both picks and allows cancellation by keyboard, button and close',
    async ({ events, home, api }) => {
      const screen = entry === 'Events' ? events : home;
      const dialog = screen.publish;
      const title = 'Family print workshop';
      await screen.open();
      await screen.review(title);
      await expect(dialog.root).toHaveAccessibleName('Put this event on the home page?');
      await expect(dialog.message).toHaveText(
        title + ' becomes the first thing every visitor sees. It replaces Seashore safari.',
      );
      await expect(dialog.photo).toHaveAccessibleName('Children printing with paint');
      await expect(dialog.photo).toHaveAttribute('src', '/api/admin/photos/p1');
      await screen.checkAccessibility();
      await dialog.escape();
      await expect(dialog.root).toBeHidden();
      await screen.review(title);
      await dialog.cancel();
      await expect(dialog.root).toBeHidden();
      await screen.review(title);
      await dialog.close();
      await expect(dialog.root).toBeHidden();
      if (entry === 'Events') {
        await expect(events.homeMarker('Seashore safari')).toBeVisible();
      } else {
        await expect(home.choice(title)).toBeChecked();
        await expect(home.staged).toBeVisible();
        await expect(home.liveChoice).toContainText('Seashore safari');
      }
      expect(api.data.defaultId).toBe('seashore');
      expect(homeWrites(api)).toEqual([]);
    },
  );

  test(
    entry + ' preserves a failed change, retries once and marks the new pick live',
    async ({ events, home, api }) => {
      const screen = entry === 'Events' ? events : home;
      const title = 'Family print workshop';
      const dialog = screen.publish;
      api.session.me = api.members[1];
      if (entry === 'Home page') await home.fit(1280);
      await screen.open();
      await screen.review(title);
      const conflict = entry === 'Home page';
      await api.failNext(
        'home',
        conflict ? 409 : 503,
        'This event changed. Check it and try again.',
      );
      await dialog.accept();
      await expect(dialog.error).toContainText(
        conflict ? 'This event changed' : 'Couldn’t save your changes',
      );
      await expect(dialog.root).toContainText(title);
      expect(api.data.defaultId).toBe('seashore');
      const release = await api.hold('home');
      try {
        await dialog.accept();
        await expect(dialog.submitButton).toBeDisabled();
        await expect(dialog.cancelButton).toBeDisabled();
        await expect(dialog.closeButton).toBeDisabled();
        await expect(dialog.error).toBeHidden();
        await dialog.escape();
        await expect(dialog.root).toBeVisible();
      } finally {
        release();
      }
      await expect(dialog.root).toBeHidden();
      await expect(screen.status).toContainText('Home page updated');
      expect(api.data.defaultId).toBe('print');
      expect(homeWrites(api)).toHaveLength(1);
      if (entry === 'Events') {
        await expect(events.homeMarker(title)).toBeVisible();
        await expect(events.homeMarker('Seashore safari')).toHaveCount(0);
        await events.viewLive();
        await home.expectPath('/home-page');
      } else {
        await expect(home.status).toContainText('Visitors see Family print workshop now');
        await home.dismissNotice();
        await expect(home.status).toBeHidden();
        await expect(home.publishButton).toBeHidden();
      }
      await expect(home.previewTitle).toHaveText(title);
      await expect(home.live).toBeVisible();
      await home.reload();
      await expect(home.choice(title)).toBeChecked();
      await expect(home.liveChoice).toContainText(title);
    },
  );
}

test('ends the editing session if publication access expires', async ({ home, api }) => {
  await home.open();
  await home.review('Family print workshop');
  api.session.me = null;
  await home.publish.accept();
  await home.expectPath('/sign-in?state=expired');
  await expect(home.status).toContainText('Your session ended');
  await expect(home.publish.root).toHaveCount(0);
  expect(api.data.defaultId).toBe('seashore');
});
