// Acceptance Test
// Traces to: L2-115, L2-117
// Description: Search, filter and select an eligible event for the home page.
import { expect, test } from '../fixtures/admin';

test('searches by title, venue or organiser and combines filters from the keyboard', async ({
  admin,
  page,
}) => {
  await admin.open('/events');
  const rows = page.getByRole('tabpanel').getByRole('listitem');
  await expect(rows).toHaveCount(5);
  for (const width of [320, 390, 768, 1024, 1440]) await admin.fit(width);
  await admin.checkAccessibility();
  const search = page.getByRole('searchbox', { name: 'Search events' });
  for (const query of ['Print Workshop', ' HOVE museum ', 'Brighton museums']) {
    await search.fill(query);
    await expect(rows).toHaveCount(1);
    await expect(rows).toContainText('Family print workshop');
  }
  await page.getByRole('tab', { name: /^All/ }).press('ArrowRight');
  await expect(page.getByRole('tab', { name: /Needs images/ })).toHaveAttribute(
    'aria-selected',
    'true',
  );
  await expect(page.getByRole('heading', { name: /No events match/ })).toBeVisible();
  await admin.button('Clear search and filters').click();
  await expect(search).toHaveValue('');
  await page.getByRole('tab', { name: /Needs images/ }).click();
  await expect(rows).toHaveCount(3);
  await expect(rows).toContainText(['Seashore safari', 'Lantern parade', 'Feeding time']);
  await page.getByRole('tab', { name: /Drafts/ }).click();
  await expect(rows).toHaveCount(1);
  await expect(rows).toContainText('Storytime');
});

test('loads, retries and refreshes an empty catalogue, then pages through results', async ({
  admin,
  page,
}) => {
  const [first] = admin.api.data.events.splice(0);
  await admin.failNext('events');
  const release = await admin.hold('events');
  try {
    await admin.open('/events');
    await expect(admin.status).toContainText('Loading events');
  } finally {
    release();
  }
  await expect(admin.alert).toContainText('Couldn’t load events');
  await admin.button('Try again').click();
  await expect(admin.heading('No events yet')).toBeVisible();
  admin.api.data.events = Array.from({ length: 31 }, (_, i) => ({
    ...first,
    id: String(i),
    title: 'Event ' + (i + 1),
  }));
  await admin.button('Check again').click();
  const rows = page.getByRole('tabpanel').getByRole('listitem');
  await expect(rows).toHaveCount(30);
  await admin.button('Show more events').click();
  await expect(rows).toHaveCount(31);
  await expect(admin.text('Event 31')).toBeVisible();
});

test('explains ineligible and already-live picks, then opens the image manager from the keyboard', async ({
  admin,
  page,
}) => {
  await admin.open('/events');
  for (const [title, reason] of [
    ['Seashore safari', 'Already on the home page'],
    ['Lantern parade', 'Needs a cover image'],
    ['Storytime', 'Draft'],
    ['Feeding time', 'Cover needs alt text'],
  ]) {
    const actions = admin.button('Actions for ' + title);
    await actions.press('ArrowUp');
    const unavailable = page.getByRole('menuitem').filter({ hasText: reason });
    await expect(unavailable).toBeDisabled();
    await unavailable.press('Escape');
    await expect(actions).toBeFocused();
  }
  await admin.button('Actions for Lantern parade').press('ArrowDown');
  const manage = page.getByRole('menuitem', { name: 'Manage images' });
  await expect(manage).toBeFocused();
  await manage.press('Enter');
  await expect(page).toHaveURL(/\/events\/lanterns\/images$/);
  await expect(admin.title).toHaveText('Lantern parade');
  expect(admin.api.requests).not.toContain('PUT /api/admin/home');
});

test('publishes from the event menu only after confirmation and follows View to the live preview', async ({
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
  expect(admin.api.data.defaultId).toBe('seashore');
  await admin.button('Actions for Family print workshop').click();
  await page.getByRole('menuitem', { name: 'Put on the home page' }).click();
  const release = await admin.hold('home');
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
  expect(admin.api.requests.filter((item) => item === 'PUT /api/admin/home')).toHaveLength(1);
});

test('previews phone and desktop, discards, retries a failed publication and persists the selection', async ({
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
  expect(admin.api.requests).not.toContain('PUT /api/admin/home');
  await next.check();
  await admin.button('Put it live').click();
  await admin.button('Cancel').click();
  await expect(admin.confirmation).toBeHidden();
  await expect(next).toBeChecked();
  await admin.button('Put it live').click();
  const confirm = admin.confirmation.getByRole('button', { name: 'Put it live' });
  await admin.failNext('home', 409, 'This event changed. Check it and try again.');
  await confirm.click();
  await expect(admin.alert).toContainText('This event changed');
  expect(admin.api.data.defaultId).toBe('seashore');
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
