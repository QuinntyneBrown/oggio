// Acceptance Test
// Traces to: L2-389
// Description: An event page ends with "Eat nearby" when restaurants are turned on in feeds, and shows nothing while they are off.
import { expect, test as app } from '../fixtures/app';
import { fullEvent } from '../fixtures/event';
import { EventPage } from '../pages/event';

const test = app.extend<{ event: EventPage }>({
  event: async ({ api, page }, use) => {
    void api;
    const event = new EventPage(page);
    await event.serve(fullEvent);
    await use(event);
  },
});

test('lists places to eat after the event, each linking to its page (L2-389)', async ({
  event,
  page,
}) => {
  await page.route('**/api/restaurants/feed', (route) =>
    route.fulfill({
      json: {
        enabled: true,
        restaurants: [
          {
            slug: 'pasta-corner',
            name: 'Pasta Corner',
            cuisine: 'Italian',
            priceRange: 2,
            openNow: true,
          },
        ],
      },
    }),
  );
  await event.visit();
  const link = page.getByRole('link', { name: /Pasta Corner/ });
  await expect(page.getByRole('heading', { name: 'Eat nearby' })).toBeVisible();
  await expect(link).toHaveAttribute('href', '/r/pasta-corner');
  await expect(link).toContainText('Place to eat · Open now');
  await expect(link).toContainText('Italian · $$');
});

test('shows nothing while restaurants are off in feeds (L2-389)', async ({ event, page }) => {
  await event.visit();
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Eat nearby' })).toHaveCount(0);
});
