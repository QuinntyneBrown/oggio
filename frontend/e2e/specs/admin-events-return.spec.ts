// Acceptance Test
// Traces to: L2-402
// Description: "< Events" and the browser's Back return to the Events list as it was left.
import { expect, test } from '../fixtures/admin';
import type { AdminEventsPage } from '../pages/admin-events';
import type { AdminServer } from '../fixtures/admin-api';

/** Forty events, so that the one opened is far down the list. */
function many(api: AdminServer) {
  const [first] = api.data.events;
  api.data.events = Array.from({ length: 40 }, (_, i) => ({
    ...first,
    id: 'e' + (i + 1),
    title: 'Event ' + (i + 1),
    images: first.images.map((image) => ({ ...image })),
  }));
}

/** Search and sort, then scroll to "Event 12": the 37th row in this order. */
async function leave(events: AdminEventsPage) {
  await events.open();
  await events.search('Event');
  await events.act('Query');
  await events.apply('ORDER BY title DESC');
  await expect(events.shown).toHaveText('40 of 40');
  // A new order starts the list again from the top, so wait for it before scrolling.
  await expect(events.position(1)).toContainText('Event 9');
  // Only the rows near the screen are in the page, so go to the end first (L2-403).
  await events.scrollToEnd();
  return events.scrollTo('Event 12');
}

async function expectAsLeft(events: AdminEventsPage, scroll: number) {
  await expect(events.searchBox).toHaveValue('Event');
  await expect(events.query.input).toHaveValue('ORDER BY title DESC');
  await expect(events.shown).toHaveText('40 of 40');
  await expect(events.position(37)).toContainText('Event 12');
  await expect(events.row('Event 12')).toBeInViewport();
  await expect.poll(() => events.scrolled()).toBeGreaterThan(scroll - 40);
}

test('"< Events" returns to the search, order, rows and scroll the editor left', async ({
  api,
  events,
  images,
  detailsPage: details,
}) => {
  many(api);
  const scroll = await leave(events);
  await events.openGallery('Event 12');
  await events.expectPath('/events/e12/images');
  await images.goBack();
  await expectAsLeft(events, scroll);

  // Moving between the event's views keeps the way back.
  await events.openGallery('Event 12');
  await details.showDetails();
  await events.expectPath('/events/e12/details');
  await details.leave();
  await expectAsLeft(events, scroll);
});

test("the browser's Back returns to the list as it was left", async ({ api, events }) => {
  many(api);
  const scroll = await leave(events);
  await events.openGallery('Event 12');
  await events.expectPath('/events/e12/images');
  await events.back();
  await expectAsLeft(events, scroll);
});

test('a saved change shows in its row and the place is kept', async ({ api, events, images }) => {
  many(api);
  const scroll = await leave(events);
  await expect(events.row('Event 12')).toContainText('1 missing alt text', { useInnerText: true });
  await events.openGallery('Event 12');
  await images.choose('Image 3 without alt text');
  await images.editAlt('Tide pools at low tide');
  await images.saveAlt();
  await expect(images.notice).toContainText('Alt text saved.');
  await images.goBack();
  await expectAsLeft(events, scroll);
  await expect(events.row('Event 12')).not.toContainText('missing alt text', {
    useInnerText: true,
  });
});

test('an event opened from a direct link returns to the plain Events list', async ({
  events,
  images,
}) => {
  await images.visit('seashore');
  await images.goBack();
  await events.expectPath('/events');
  await expect(events.searchBox).toHaveValue('');
  await expect(events.rows).toHaveCount(5);
});
