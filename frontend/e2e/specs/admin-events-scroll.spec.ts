// Acceptance Test
// Traces to: L2-403
// Description: Admin Events is one virtually scrolled list with the count of matches above it.
import { expect, test } from '../fixtures/admin';
import type { AdminServer } from '../fixtures/admin-api';

/** Replaces the catalogue with numbered copies of its first event. */
function many(api: AdminServer, count: number) {
  api.data.events = Array.from({ length: count }, (_, i) => ({
    ...api.data.events[0],
    id: String(i + 1),
    title: 'Event ' + (i + 1),
  }));
}

test('scrolls to the last of 5,000 events with no Show more button and few rows in the page', async ({
  events,
  api,
}) => {
  many(api, 5000);
  await events.open();
  await expect(events.shown).toHaveText('5,000 of 5,000');
  await expect(events.button('Show more events')).toHaveCount(0);
  expect(await events.rows.count()).toBeLessThanOrEqual(60);
  const calls = events.watchApi();
  await events.scrollToEnd();
  const last = events.position(5000);
  await expect(last).toBeInViewport();
  await expect(last).toContainText('Event 5000');
  await expect(last).toHaveAttribute('aria-setsize', '5000');
  expect(await events.rows.count()).toBeLessThanOrEqual(60);
  expect(calls).toEqual([]);
});

test('scrolling part way keeps only the rows near the screen and the height of the rest', async ({
  events,
  api,
}) => {
  many(api, 2000);
  await events.open();
  await expect(events.position(1)).toBeVisible();
  const height = await events.listHeight();
  await events.scrollBy(20000);
  await expect(events.position(1)).toHaveCount(0);
  const near = await events.positions();
  expect(near.length).toBeGreaterThan(0);
  expect(near.length).toBeLessThanOrEqual(60);
  // The rows in the page follow on from each other.
  expect(near).toEqual(near.map((_, i) => near[0] + i));
  expect(Math.abs((await events.listHeight()) - height)).toBeLessThan(height * 0.1);
});

test('the count follows the search and a new search starts again from the top', async ({
  events,
  api,
}) => {
  many(api, 1200);
  await events.open();
  await expect(events.shown).toHaveText('1,200 of 1,200');
  await events.scrollBy(30000);
  await expect(events.position(1)).toHaveCount(0);
  await events.search('Event 11');
  await expect(events.shown).toHaveText('111 of 1,200');
  await expect(events.position(1)).toBeInViewport();
  await expect(events.position(1)).toContainText('Event 11');
  await expect(events.position(1)).toHaveAttribute('aria-setsize', '111');
});

test('Tab moves through every row in order and Enter opens one', async ({ events, api }) => {
  many(api, 300);
  await events.open();
  await events.openLink('Event 1').focus();
  for (let row = 2; row <= 40; row++) {
    await events.nextRow();
    await expect(events.openLink('Event ' + row)).toBeFocused();
  }
  await expect(events.openLink('Event 40')).toBeInViewport();
  await events.previousRow();
  await expect(events.openLink('Event 39')).toBeFocused();
  await events.openFocused();
  await events.expectPath('/events/39/images');
});
