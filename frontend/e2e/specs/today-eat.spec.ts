// Acceptance Test
// Traces to: L2-389
// Description: Today ends with a few places to eat when restaurants are turned on in feeds, after the picks, and shows nothing while they are off.
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

const feed = {
  enabled: true,
  restaurants: [
    {
      slug: 'pasta-corner',
      name: 'Pasta Corner',
      cuisine: 'Italian',
      priceRange: 2,
      openNow: true,
    },
    {
      slug: 'bangkok-table',
      name: 'Bangkok Table',
      cuisine: 'Thai',
      priceRange: 1,
      openNow: false,
    },
  ],
};

test('ends with places to eat after the pick, each linking to its page (L2-389 criteria 4 and 5)', async ({
  today,
  page,
}) => {
  await page.route('**/api/restaurants/feed', (route) => route.fulfill({ json: feed }));
  await today.open();
  await expect(today.heading('Splash morning')).toBeVisible();
  const section = page.getByRole('region', { name: 'Places to eat' });
  await expect(section.getByRole('listitem')).toHaveCount(2);
  await expect(section.getByRole('link', { name: /Pasta Corner/ })).toHaveAttribute(
    'href',
    '/r/pasta-corner',
  );
  await expect(section.getByRole('link', { name: 'See all places to eat' })).toHaveAttribute(
    'href',
    '/restaurants',
  );
  await expect(section.getByRole('listitem').first()).toContainText('Open now');
  await expect(section.getByRole('listitem').last()).toContainText('Closed now');
});

test('shows no places to eat while they are off (L2-389 criterion 1)', async ({ today, page }) => {
  await today.open();
  await expect(today.heading('Splash morning')).toBeVisible();
  await expect(page.getByRole('region', { name: 'Places to eat' })).toHaveCount(0);
});
