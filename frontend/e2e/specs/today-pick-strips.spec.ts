// Acceptance Test
// Traces to: L2-033, L2-034, L2-236, L2-237, L2-240
// Description: Today's picks are slim strips with an add pill and a ⋯ menu, followed by who they were picked for.
import type { Page } from '@playwright/test';
import { day } from '../fixtures/day';
import { expect, test } from '../fixtures/app';

test.use({ complete: true, reducedMotion: 'reduce', viewport: { width: 1060, height: 900 } });

const [splash] = day.picks;
const games = { ...splash, id: 'games', title: 'Outdoor games', reason: 'Leo likes to run.' };

async function serve(page: Page) {
  await page.route('**/api/household', (route) =>
    route.fulfill({
      json: {
        next: null,
        placeName: 'Toronto',
        travelLimit: 25,
        steps: [
          { key: 'name', values: ['Ada'] },
          { key: 'home', values: ['With a partner and kids'] },
          { key: 'partner-name', values: ['Luca'] },
          { key: 'child1-name', values: ['Leo'] },
          { key: 'child2-name', values: ['Mia'] },
          { key: 'location', values: ['43.65', '-79.38', 'America/Toronto'] },
          { key: 'cars', values: ['One'] },
          { key: 'travel', values: ['25'] },
        ],
      },
    }),
  );
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, picks: [splash, games], travelLimit: 25 } }),
  );
}

const strip = (page: Page, title: string) =>
  page.getByRole('region', { name: "Today's picks" }).getByRole('article', { name: title });

test('shows each pick as a slim strip with its facts, title, venue and add pill', async ({
  page,
  today,
}) => {
  await serve(page);
  await today.open();
  const first = strip(page, 'Splash morning');
  await expect(first.getByText('11:00 AM – 12:00 PM')).toBeVisible();
  await expect(first.getByText('Price: Free')).toBeVisible();
  await expect(first.getByText('20 min drive')).toBeVisible();
  await expect(first.getByText('Pool', { exact: true })).toBeVisible();
  await expect(first.getByRole('heading', { level: 2, name: 'Splash morning' })).toBeVisible();
  await expect(first.getByRole('link', { name: 'Open Splash morning' })).toBeVisible();
  await expect(first).toHaveAttribute('title', 'Mia loves swimming.');
  const add = first.getByRole('button', { name: 'Add to today’s plans: Splash morning' });
  await expect(add).toHaveCSS('height', '32px');
  await expect(add).toHaveCSS('border-radius', /px/);
  // The reason waits behind ⋯ (L2-237).
  await expect(first.getByText('Mia loves swimming.')).toHaveCount(0);

  const one = (await first.boundingBox())!;
  const two = (await strip(page, 'Outdoor games').boundingBox())!;
  expect(one.height).toBeGreaterThan(120);
  expect(one.height).toBeLessThan(140);
  expect(two.y).toBe(one.y);
  expect(two.width).toBeCloseTo(one.width, 0);

  await page.setViewportSize({ width: 400, height: 900 });
  const narrow = [
    (await first.boundingBox())!,
    (await strip(page, 'Outdoor games').boundingBox())!,
  ];
  expect(narrow[1].y - narrow[0].y - narrow[0].height).toBeCloseTo(12, 0);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(400);
  const art = (await first.getByRole('link', { name: 'Open Splash morning' }).boundingBox())!;
  expect(art.width).toBe(88);
  expect(art.height).toBe(104);
});

test('⋯ opens a menu with the reason, the check and the pick’s actions', async ({
  page,
  today,
}) => {
  await serve(page);
  await today.open();
  const first = strip(page, 'Splash morning');
  const more = first.getByRole('button', { name: 'More for Splash morning' });
  await expect(more).toHaveAttribute('aria-haspopup', 'menu');
  await expect(more).toHaveAttribute('aria-expanded', 'false');
  await more.click();
  await expect(more).toHaveAttribute('aria-expanded', 'true');
  await expect(page.getByRole('menu', { name: 'More for Splash morning' })).toBeVisible();
  const menu = first.locator('.menu');
  await expect(menu.getByText('Why it fits: Mia loves swimming.')).toBeVisible();
  await expect(menu.getByText('Verified today')).toBeVisible();
  await expect(menu.getByRole('menuitem')).toHaveText([
    /^See the listing/,
    'Save event',
    'Not interested',
  ]);
  const listing = menu.getByRole('menuitem', {
    name: 'See the listing for Splash morning (opens in a new tab)',
  });
  await expect(listing).toHaveAttribute('target', '_blank');
  await expect(listing).toBeFocused();
  await page.keyboard.press('ArrowDown');
  await expect(menu.getByRole('menuitem', { name: 'Save event' })).toBeFocused();
  await page.keyboard.press('Escape');
  await expect(menu).toHaveCount(0);
  await expect(more).toBeFocused();

  await more.click();
  await page.mouse.click(5, 5);
  await expect(menu).toHaveCount(0);
});

test('saves the event from the menu and reads Saved', async ({ page, today }) => {
  await serve(page);
  await page.route('**/api/household/records', (route) =>
    route.fulfill({ status: 201, json: { listingId: 'splash' } }),
  );
  await today.open();
  const first = strip(page, 'Splash morning');
  await first.getByRole('button', { name: 'More for Splash morning' }).click();
  await page.getByRole('menuitem', { name: 'Save event' }).click();
  await first.getByRole('button', { name: 'More for Splash morning' }).click();
  await expect(page.getByRole('menuitem', { name: 'Saved' })).toBeVisible();
});

test('says who the picks are for and links to Personalisation and the week ahead', async ({
  page,
  today,
}) => {
  await serve(page);
  await today.open();
  await expect(
    page.getByText('Picked for Ada, Luca, Leo and Mia · Within 25 min of Toronto · one car'),
  ).toBeVisible();
  await expect(page.getByRole('link', { name: 'Personalisation' })).toHaveAttribute(
    'href',
    '/personalisation',
  );
  await expect(page.getByRole('link', { name: 'The week ahead' })).toHaveAttribute(
    'href',
    '/ahead',
  );

  // Tab visits each strip's image, title, add pill and ⋯, then the line's links (L2-236).
  await strip(page, 'Splash morning').getByRole('link', { name: 'Open Splash morning' }).focus();
  const names = [];
  for (let i = 0; i < 9; i++) {
    names.push(
      await page.evaluate(
        () =>
          document.activeElement?.getAttribute('aria-label') ??
          document.activeElement?.textContent?.trim(),
      ),
    );
    await page.keyboard.press('Tab');
  }
  expect(names).toEqual([
    'Open Splash morning',
    'Splash morning',
    'Add to today’s plans: Splash morning',
    'More for Splash morning',
    'Open Outdoor games',
    'Outdoor games',
    'Add to today’s plans: Outdoor games',
    'More for Outdoor games',
    'Personalisation',
  ]);
});
