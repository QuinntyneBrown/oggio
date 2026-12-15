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

test('searches the home picker and follows a disabled candidate to its image editor', async ({
  admin,
  page,
}) => {
  await admin.open('/home-page');
  await expect(page.getByRole('radio', { name: /Storytime/ })).toBeDisabled();
  await expect(page.getByRole('radio', { name: /Feeding time/ })).toBeDisabled();
  const find = page.getByRole('searchbox', { name: 'Find an event' });
  await find.fill('missing event');
  await expect(admin.status).toContainText('No events found');
  await admin.button('Clear search').click();
  await find.fill('Arts Club');
  await expect(page.getByRole('radio', { name: /Lantern parade/ })).toBeDisabled();
  await admin.link('Fix in Events for Lantern parade').click();
  await expect(admin.title).toHaveText('Lantern parade');
});
