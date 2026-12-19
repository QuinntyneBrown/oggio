// Acceptance Test
// Traces to: L2-300, L2-039, L2-137
// Description: Open an event's page from a pick, a carousel card or an outing, keep the organiser's listing, and come back to the same place.
import { expect, type Page } from '@playwright/test';
import type { DiscoveryWindow } from '@oggio/api';
import { test as app } from '../fixtures/app';
import { carouselDay, freeToday } from '../fixtures/carousels';
import { day } from '../fixtures/day';
import { eventId, eventSlug, fullEvent } from '../fixtures/event';
import { EventPage } from '../pages/event';
import { TodayCarouselPage } from '../pages/today-carousel';

const test = app.extend<{ event: EventPage; row: TodayCarouselPage }>({
  event: async ({ api, page }, use) => {
    void api;
    await use(new EventPage(page));
  },
  row: async ({ page }, use) => use(new TodayCarouselPage(page)),
});
test.use({ complete: true });

/** Today's picks carry the whole ID in upper case. */
const whole = (eventId + 'a1b2c3d4e5f60718293a4b5c6d7e8f90112233445566778899').toUpperCase();
const pick = {
  ...day.picks[0],
  id: whole,
  title: fullEvent.title,
  venue: fullEvent.venue,
  url: fullEvent.url,
};
const page0 = '/e/' + eventSlug;

async function serveToday(page: Page, picks: unknown[]) {
  await page.route('**/api/today', (route) => route.fulfill({ json: { ...day, picks } }));
  await page.route('**/api/today/carousels', (route) => route.fulfill({ json: carouselDay }));
  // A listing image that cannot be drawn.
  await page.route('**/images/missing.jpg', (route) =>
    route.fulfill({ contentType: 'image/jpeg', body: 'not an image' }),
  );
}

test('links a pick’s title to its event page and keeps the listing (L2-300 criteria 1 and 3, L2-039 criterion 2)', async ({
  event,
  page,
  today,
}) => {
  const unlisted = { ...pick, id: 'B'.repeat(64), title: 'Forest walk', venue: 'Trailhead' };
  delete (unlisted as { url?: string }).url;
  await serveToday(page, [pick, unlisted]);
  await event.serve(fullEvent);
  await event.serveFit(204);
  await today.open();

  const title = today.pick(pick.title).getByRole('link', { name: pick.title, exact: true });
  await expect(title).toHaveAttribute('href', page0);
  await expect(title).not.toHaveAttribute('target');
  await today.openMenu(pick.title);
  await expect(today.listing(pick.title)).toHaveAttribute('href', fullEvent.url);
  await expect(today.listing(pick.title)).toHaveAttribute('target', '_blank');
  await page.keyboard.press('Escape');

  // With no listing, the image and the title, the strip's only links, open the event's page.
  const links = today.pick('Forest walk').getByRole('link');
  await expect(links).toHaveCount(2);
  for (const link of await links.all())
    await expect(link).toHaveAttribute('href', '/e/forest-walk-trailhead-' + 'b'.repeat(16));
  await today.openMenu('Forest walk');
  await expect(
    today.menu('Forest walk').getByRole('menuitem', { name: /See the listing/ }),
  ).toHaveCount(0);
  await page.keyboard.press('Escape');

  await title.click();
  await expect(page).toHaveURL(page0);
  await expect(event.heading(fullEvent.title)).toBeFocused();
  await event.back.click();
  await expect(page).toHaveURL('/today');
  await expect(today.heading(pick.title)).toBeVisible();
});

test('gives a card with no event ID, such as a sample, no event page link (L2-300 criterion 4)', async ({
  page,
  today,
}) => {
  const sample = { ...pick, id: undefined };
  await serveToday(page, [sample]);
  await today.open();
  await expect(today.heading(pick.title)).toBeVisible();
  // Neither the image nor the title is a link; the listing waits behind ⋯.
  await expect(today.pick(pick.title).getByRole('link')).toHaveCount(0);
  await today.openMenu(pick.title);
  await expect(today.listing(pick.title)).toBeVisible();
});

for (const how of ['Back', 'the browser']) {
  test(`opens a carousel card’s event page in the same tab and returns to the same place with ${how} (L2-300 criteria 2 and 5, L2-137 criterion 6)`, async ({
    event,
    page,
    row,
  }) => {
    await page.setViewportSize({ width: 390, height: 700 });
    const events = freeToday.events.map((item, index) =>
      index === 19
        ? { ...item, id: whole.toLowerCase(), title: fullEvent.title, venue: fullEvent.venue }
        : item,
    );
    await serveToday(page, day.picks);
    await page.route('**/api/today/carousels/free-today', (route) =>
      route.fulfill({ json: { ...freeToday, events } }),
    );
    await event.serve(fullEvent);
    await event.serveFit(204);
    await row.visit('free-today');
    const card = row.events.nth(19);
    await expect(card).toHaveAttribute('href', page0);
    await expect(card).not.toHaveAttribute('target');
    await expect(card).toHaveAccessibleName(/^Animal tales storytime, .*Oggio score 79, [^()]+$/);
    // The listing is beside the card, never inside it.
    const listing = row.organiser(fullEvent.title);
    await expect(listing).toHaveAttribute('href', 'https://example.org/p19');
    await expect(listing).toHaveAttribute('target', '_blank');
    await expect(listing).toHaveAttribute('rel', 'noopener noreferrer');
    await expect(card.locator('a')).toHaveCount(0);
    const target = (await listing.boundingBox())!;
    expect(Math.min(target.width, target.height)).toBeGreaterThanOrEqual(44);

    await card.scrollIntoViewIfNeeded();
    const left = await row.scrolled();
    expect(left).toBeGreaterThan(100);
    await card.click();
    await expect(page).toHaveURL(page0);
    await expect(event.heading(fullEvent.title)).toBeFocused();
    expect(await row.scrolled()).toBe(0);
    if (how === 'Back') await event.back.click();
    else await row.goBack();
    await expect(page).toHaveURL('/today/carousels/free-today');
    await expect(row.events).toHaveCount(22);
    await expect.poll(() => row.scrolled()).toBe(left);
  });
}

test('links an Ahead outing’s title to its event page and keeps the listing (L2-300 criteria 1 and 4)', async ({
  ahead,
  event,
  page,
}) => {
  const session = {
    title: fullEvent.title,
    venue: fullEvent.venue,
    url: fullEvent.url,
    start: '2026-07-11T14:00:00-04:00',
    end: '2026-07-11T15:15:00-04:00',
    minutes: 10,
    price: 0,
    category: 'Stories',
    interests: [],
    provider: 'Ottawa Public Library',
    audience: 'All ages',
    minAge: 0,
    maxAge: 120,
    verifiedToday: true,
    confidence: 'Verified',
  };
  const listings = {
    asOf: '2026-07-11T08:00:00-04:00',
    days: 7,
    travel: 'walk',
    travelLimit: 25,
    timeZone: 'America/Toronto',
    checkedCount: 2,
    events: [
      { ...session, id: whole.toLowerCase() },
      { ...session, title: 'Imported craft club' },
    ],
  } as DiscoveryWindow;
  await page.route('**/api/forecast?days=7', (route) =>
    route.fulfill({ json: [{ ...day, optionCount: 2 }] }),
  );
  await page.route('**/api/discovery**', (route) => route.fulfill({ json: listings }));
  await event.serve(fullEvent);
  await event.serveFit(204);
  await page.goto('/ahead');
  await ahead.button('Browse 2 outings').click();

  const outing = page.getByRole('article', { name: fullEvent.title });
  const title = outing.getByRole('link', { name: fullEvent.title, exact: true });
  await expect(title).toHaveAttribute('href', page0);
  await expect(title).not.toHaveAttribute('target');
  await expect(outing.getByRole('link', { name: /See the listing/ })).toHaveAttribute(
    'href',
    fullEvent.url,
  );
  // An outing from an imported file has no event ID, so no event page.
  const imported = page.getByRole('article', { name: 'Imported craft club' });
  await expect(imported.getByRole('heading', { name: 'Imported craft club' })).toBeVisible();
  await expect(
    imported.getByRole('link', { name: 'Imported craft club', exact: true }),
  ).toHaveCount(0);
  await expect(imported.locator('a[href^="/e/"]')).toHaveCount(0);

  await title.click();
  await expect(page).toHaveURL(page0);
  await expect(event.heading(fullEvent.title)).toBeFocused();
});
