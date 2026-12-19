// Acceptance Test
// Traces to: L2-415, L2-416
// Description: Narrow Today with the vibe and When chips, and see Top 10 for you this week.
import type { Page } from '@playwright/test';
import type { CarouselDay, CarouselEvent } from '@oggio/api';
import { carouselDay } from '../fixtures/carousels';
import { day } from '../fixtures/day';
import { expect, test as app } from '../fixtures/app';
import { TodayCarouselsPage } from '../pages/today-carousels';

const test = app.extend<{ rows: TodayCarouselsPage }>({
  rows: async ({ api, page }, use) => {
    void api;
    await use(new TodayCarouselsPage(page));
  },
});

test.use({ complete: true, viewport: { width: 1060, height: 800 } });

const today = { ...day, travelLimit: 25, travelMode: 'drive' };

/** Outdoor cards on today's date, everything else on Sunday and indoors. */
const tagged: CarouselDay = {
  ...carouselDay,
  carousels: carouselDay.carousels.map((row) => ({
    ...row,
    events: row.events.map((event, i) =>
      i % 2 === 0
        ? { ...event, vibes: ['outdoors', 'free'] }
        : { ...event, vibes: ['culture'], start: '2026-07-12T10:00:00-04:00' },
    ),
  })),
};

const top: CarouselEvent[] = Array.from({ length: 10 }, (_, i) => ({
  id: 'top' + i,
  title: 'Top outing ' + (i + 1),
  venue: 'Hall ' + i,
  start: '2026-07-1' + (1 + (i % 6)) + 'T10:00:00-04:00',
  minutes: 10,
  mode: 'drive',
  price: 0,
  imagePath: null,
  url: 'https://example.org/top' + i,
  score: 95 - i,
  vibes: i % 3 === 0 ? ['animals', 'outdoors'] : ['music'],
}));

async function serve(page: Page, events: CarouselEvent[] = top) {
  await page.route('**/api/today', (route) => route.fulfill({ json: today }));
  await page.route('**/api/today/carousels', (route) => route.fulfill({ json: tagged }));
  await page.route('**/api/today/top', (route) => route.fulfill({ json: { events } }));
  // A listing image that cannot be drawn.
  await page.route('**/images/missing.jpg', (route) =>
    route.fulfill({ contentType: 'image/jpeg', body: 'not an image' }),
  );
}

const vibes = (page: Page) => page.getByRole('group', { name: 'Vibe' });
const when = (page: Page) => page.getByRole('group', { name: 'When' });
const chip = (page: Page, group: 'Vibe' | 'When', name: string) =>
  page.getByRole('group', { name: group }).getByRole('button', { name, exact: true });
const topRow = (rows: TodayCarouselsPage) => rows.row('Top 10 for you this week');

test('ranks the week’s top ten after the vibe chips', async ({ page, rows }) => {
  await serve(page);
  await rows.open();
  await expect(page.getByRole('heading', { name: 'Pick your vibe', level: 2 })).toBeVisible();
  await expect(vibes(page).getByRole('button')).toHaveText([
    'All',
    'Outdoors',
    'Animals',
    'Creative',
    'Culture',
    'Music',
    'Active',
    'Free',
    'Little ones',
  ]);
  await expect(chip(page, 'Vibe', 'All')).toHaveAttribute('aria-pressed', 'true');
  await expect(topRow(rows)).toContainText('Ranked for your household');
  await expect(rows.cards('Top 10 for you this week')).toHaveCount(10);
  await expect(rows.cards('Top 10 for you this week').first()).toHaveAccessibleName(
    /^1\. Top outing 1,/,
  );
  await expect(rows.cards('Top 10 for you this week').nth(9)).toHaveAccessibleName(
    /^10\. Top outing 10,/,
  );
  const all = topRow(rows).getByRole('link', { name: 'See all of the week ahead' });
  await expect(all).toHaveAttribute('href', '/ahead');
  await expect(when(page).getByRole('button')).toHaveText(['Today', 'This weekend', 'This week']);
  expect(await rows.accessibilityIssues()).toEqual([]);
});

test('a vibe narrows the top ten and every row, keeping ranks', async ({ page, rows }) => {
  await serve(page);
  await rows.open();
  await chip(page, 'Vibe', 'Animals').click();
  await expect(chip(page, 'Vibe', 'Animals')).toHaveAttribute('aria-pressed', 'true');
  await expect(chip(page, 'Vibe', 'All')).toHaveAttribute('aria-pressed', 'false');
  const ranked = rows.cards('Top 10 for you this week');
  await expect(ranked).toHaveCount(4);
  await expect(ranked.nth(1)).toHaveAccessibleName(/^4\. Top outing 4,/);
  // No row card is about animals, so the rows give way to the no-match panel.
  await expect(rows.row('This afternoon')).toHaveCount(0);
  await chip(page, 'Vibe', 'Outdoors').click();
  await expect(rows.cards('This afternoon')).toHaveCount(5);
  await expect(rows.cards('Free today')).toHaveCount(5);
  await chip(page, 'Vibe', 'All').click();
  await expect(rows.cards('Free today')).toHaveCount(10);
});

test('When keeps the rows to a time and a second press clears it', async ({ page, rows }) => {
  await serve(page);
  await rows.open();
  await chip(page, 'When', 'Today').click();
  await expect(chip(page, 'When', 'Today')).toHaveAttribute('aria-pressed', 'true');
  await expect(rows.cards('Free today')).toHaveCount(5);
  // The top ten does not follow the date.
  await expect(rows.cards('Top 10 for you this week')).toHaveCount(10);
  await chip(page, 'When', 'Today').click();
  await expect(chip(page, 'When', 'Today')).toHaveAttribute('aria-pressed', 'false');
  await expect(rows.cards('Free today')).toHaveCount(10);
});

test('nothing matching offers to clear the filters', async ({ page, rows }) => {
  await serve(page);
  await rows.open();
  await chip(page, 'Vibe', 'Culture').click();
  await chip(page, 'When', 'Today').click();
  await expect(page.getByText('Nothing in our collections matches that yet.')).toBeVisible();
  await page.getByRole('button', { name: 'Clear filters' }).click();
  await expect(chip(page, 'Vibe', 'All')).toHaveAttribute('aria-pressed', 'true');
  await expect(chip(page, 'When', 'Today')).toHaveAttribute('aria-pressed', 'false');
  await expect(rows.cards('Free today')).toHaveCount(10);
});

test('fewer than three top events leave no top row', async ({ page, rows }) => {
  await serve(page, []);
  await rows.open();
  await expect(rows.row('This afternoon')).toBeVisible();
  await expect(topRow(rows)).toHaveCount(0);
});
