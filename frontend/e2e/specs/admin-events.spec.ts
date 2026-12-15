// Acceptance Test
// Traces to: L2-115, L2-117
// Description: Search, filter and select an eligible event for the home page.
import { expect, test, includeConcert } from '../fixtures/admin-events';

test('shows the original concert, upcoming listings, image health and publication state', async ({
  events,
  api,
}) => {
  includeConcert(api);
  await events.open();
  await expect(events.rows).toHaveCount(6);
  for (const width of [320, 390, 768, 1024, 1440]) await events.fit(width);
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
  await expect(events.status).toContainText('No events match “Brighton museums”');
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
  await expect(events.status).toContainText('No events match this filter');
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

test('publishes from the event menu only after confirmation and follows View to the live preview', async ({
  api,
  admin,
  page,
}) => {
  await admin.open('/events');
  await admin.button('Actions for Family print workshop').click();
  await page.getByRole('menuitem', { name: 'Put on the home page' }).click();
  await expect(admin.confirmation).toContainText('Seashore safari');
  await admin.checkAccessibility();
  await page.keyboard.press('Escape');
  await expect(admin.confirmation).toBeHidden();
  expect(api.data.defaultId).toBe('seashore');
  await admin.button('Actions for Family print workshop').click();
  await page.getByRole('menuitem', { name: 'Put on the home page' }).click();
  const release = await api.hold('home');
  try {
    await admin.button('Put it live').click();
    await expect(admin.button('Put it live')).toBeDisabled();
    await expect(admin.button('Cancel')).toBeDisabled();
  } finally {
    release();
  }
  await expect(admin.status).toContainText('Home page updated');
  await admin.button('View').click();
  await expect(admin.heading('Family print workshop')).toBeVisible();
  await expect(admin.heading('Live now')).toBeVisible();
  expect(api.requests.filter((item) => item === 'PUT /api/admin/home')).toHaveLength(1);
});

test('previews phone and desktop, discards, retries a failed publication and persists the selection', async ({
  api,
  admin,
  page,
}) => {
  await admin.open('/home-page');
  await expect(admin.heading('Seashore safari')).toBeVisible();
  await expect(admin.link('Open oggio.ca')).toHaveAttribute('href', 'https://oggio.ca/');
  for (const width of [360, 768, 1280]) await admin.fit(width);
  await admin.checkAccessibility();
  await admin.radio('Desktop').press('ArrowRight');
  await expect(admin.radio('Phone')).toBeChecked();
  await admin.radio('Phone').press('ArrowLeft');
  await expect(admin.radio('Desktop')).toBeChecked();
  const next = page.getByRole('radio', { name: /Family print workshop/ });
  await next.check();
  await expect(admin.heading('Family print workshop')).toBeVisible();
  await expect(admin.heading('Preview · not live yet')).toBeVisible();
  await admin.button('Discard').click();
  await expect(admin.heading('Seashore safari')).toBeVisible();
  expect(api.requests).not.toContain('PUT /api/admin/home');
  await next.check();
  await admin.button('Put it live').click();
  await admin.button('Cancel').click();
  await expect(admin.confirmation).toBeHidden();
  await expect(next).toBeChecked();
  await admin.button('Put it live').click();
  const confirm = admin.confirmation.getByRole('button', { name: 'Put it live' });
  await api.failNext('home', 409, 'This event changed. Check it and try again.');
  await confirm.click();
  await expect(admin.alert).toContainText('This event changed');
  expect(api.data.defaultId).toBe('seashore');
  await confirm.click();
  await expect(admin.status).toContainText('Visitors see Family print workshop now');
  await page.reload();
  await expect(next).toBeChecked();
  await expect(admin.heading('Live now')).toBeVisible();
});

test('previews the original concert in desktop and phone crops with its full listing', async ({
  home,
  api,
}) => {
  includeConcert(api);
  api.data.defaultId = 'original';
  await home.open();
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
  await expect(home.status).toContainText('No events found');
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
