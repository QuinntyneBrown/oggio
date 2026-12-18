// Acceptance Test
// Traces to: L2-386
// Description: Anyone opens a restaurant's page: status, hours, address, only the contacts it has, family details, and the not-found state.
import { expect, test } from '../fixtures/app';

const pasta = {
  slug: 'pasta-corner',
  name: 'Pasta Corner',
  cuisine: 'Italian',
  summary: 'Pasta for the table.',
  description: 'A family place with a patio.',
  address: '12 Elgin St, Ottawa',
  area: 'Centretown',
  priceRange: 2,
  website: 'https://pastacorner.example',
  phone: '',
  bookingLink: '',
  familyDetails: ['kidsMenu', 'highChairs'],
  dietaryOptions: ['vegetarian'],
  openNow: false,
  note: 'Opens today at 11:30',
  hours: [0, 1, 2, 3, 4, 5, 6].map((weekday) => ({
    weekday,
    periods: weekday === 1 ? [] : [{ weekday, opens: '11:30', closes: '21:00' }],
  })),
  photos: [],
};

test.describe('a visitor', () => {
  test('sees the restaurant, its hours, and only the contacts it has (L2-386)', async ({
    api,
    page,
  }) => {
    void api;
    await page.route('**/api/restaurants/pasta-corner', (route) => route.fulfill({ json: pasta }));
    await page.goto('/r/pasta-corner');
    await expect(page).toHaveTitle('Pasta Corner · Oggio');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Pasta Corner');
    await expect(page.getByText('Opens today at 11:30')).toBeVisible();
    await expect(page.getByText('Italian · $$ · Centretown')).toBeVisible();
    await expect(page.getByText('Monday')).toBeVisible();
    await expect(page.getByText('11:30 – 21:00').first()).toBeVisible();
    await expect(page.getByText('12 Elgin St, Ottawa')).toBeVisible();
    await expect(page.getByRole('link', { name: 'Get directions' })).toBeVisible();
    await expect(page.getByRole('img', { name: /^Map showing / })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Website' })).toHaveAttribute(
      'href',
      'https://pastacorner.example',
    );
    await expect(page.getByRole('link', { name: 'Book a table' })).toHaveCount(0);
    await expect(page.getByRole('link', { name: /^Call/ })).toHaveCount(0);
    await expect(page.getByText('Kids menu')).toBeVisible();
    await expect(page.getByText('Vegetarian')).toBeVisible();
  });
});

test('shows the other photos under the first, and labels an illustration (L2-386)', async ({
  api,
  page,
}) => {
  void api;
  const dot = 'data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7';
  await page.route('**/api/restaurants/pasta-corner', (route) =>
    route.fulfill({
      json: {
        ...pasta,
        photos: [
          { src: dot, alt: 'The front window' },
          { src: dot, alt: 'The patio at lunch' },
          { src: dot, alt: 'A table set for a family', illustration: true },
        ],
      },
    }),
  );
  await page.goto('/r/pasta-corner');
  const more = page.getByRole('list', { name: 'More photos' }).getByRole('listitem');
  await expect(more).toHaveCount(2);
  await expect(more.first().getByRole('img')).toHaveAttribute('alt', 'The patio at lunch');
  await expect(more.last()).toContainText('Illustration');
});

test('shares the restaurant with the share sheet (L2-386)', async ({ api, page }) => {
  void api;
  await page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
  await page.route('**/api/restaurants/pasta-corner', (route) => route.fulfill({ json: pasta }));
  await page.goto('/r/pasta-corner');
  await page.getByRole('button', { name: 'Share' }).click();
  const sheet = page.getByRole('dialog', { name: 'Share this restaurant' });
  await expect(sheet.getByLabel('Link')).toHaveValue('oggio.ca/r/pasta-corner');
  const words = 'Pasta Corner — Italian in Centretown\nhttps://oggio.ca/r/pasta-corner';
  await expect(sheet.getByRole('link', { name: 'WhatsApp' })).toHaveAttribute(
    'href',
    'https://wa.me/?text=' + encodeURIComponent(words),
  );
  await sheet.getByRole('button', { name: 'Copy' }).click();
  await expect(sheet).toBeHidden();
  await expect(page.getByRole('status').filter({ hasText: 'Link copied' }).first()).toBeVisible();
  expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(
    'https://oggio.ca/r/pasta-corner',
  );
});

test.describe('a visitor to an unknown restaurant', () => {
  test.use({ mocked: false });
  test('is told it is not there (L2-386)', async ({ page }) => {
    await page.route('**/api/restaurants/nowhere', (route) =>
      route.fulfill({ status: 404, body: '' }),
    );
    await page.goto('/r/nowhere');
    await expect(
      page.getByRole('heading', { name: 'We can’t find that restaurant' }),
    ).toBeVisible();
    await expect(page.getByRole('link', { name: 'See all places to eat' })).toHaveAttribute(
      'href',
      '/restaurants',
    );
  });
});
