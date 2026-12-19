// Acceptance Test
// Traces to: L2-414, L2-137, L2-140
// Description: A carousel on Today holds events, films and places to eat in turn, and each card opens its own page.
import type { Page } from '@playwright/test';
import type { CarouselDay } from '@oggio/api';
import { carouselDay, dateNight, dateNightPage, freeToday } from '../fixtures/carousels';
import { day } from '../fixtures/day';
import { expect, test as app } from '../fixtures/app';
import { appearances, setView } from '../fixtures/reflow';
import { TodayCarouselPage } from '../pages/today-carousel';

const test = app.extend<{ rows: TodayCarouselPage }>({
  rows: async ({ api, page }, use) => {
    void api;
    await use(new TodayCarouselPage(page));
  },
});

test.use({ complete: true, viewport: { width: 1060, height: 800 } });

const inOrder = [
  '/e/outing-e1-main-library-e1',
  '/today/films/101?carousel=date-night',
  '/r/luigis-trattoria',
  '/e/outing-e2-main-library-e2',
  '/r/bangkok-garden',
  '/e/outing-e3-main-library-e3',
];

/** Today lists no films, so the film card's page must find it in its carousel. */
async function serve(
  page: Page,
  rows: CarouselDay = { ...carouselDay, carousels: [dateNight, carouselDay.carousels[2]] },
) {
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, films: [], travelLimit: 25, travelMode: 'drive' } }),
  );
  await page.route('**/api/today/carousels', (route) => route.fulfill({ json: rows }));
  await page.route('**/api/today/carousels/date-night', (route) =>
    route.fulfill({ json: dateNightPage }),
  );
  await page.route('**/api/today/carousels/free-today', (route) =>
    route.fulfill({ json: freeToday }),
  );
}

test('takes an event, a film and a place to eat in turn, each on its own card', async ({
  page,
  rows,
}) => {
  await serve(page);
  await rows.open();
  const cards = rows.cards('Date night');
  await expect(cards).toHaveCount(6);
  for (const [i, href] of inOrder.entries())
    await expect(cards.nth(i)).toHaveAttribute('href', href);
  await expect(rows.all('Date night')).toHaveCount(0);

  const film = cards.nth(1);
  await expect(film).toContainText('Film');
  await expect(film).toContainText('Opens Fri, Dec 25');
  await expect(film).toContainText('Winter Lights');
  await expect(film).toContainText('PG · 1h 52m');
  await expect(film).toHaveAccessibleName('Winter Lights, film, opens Fri, Dec 25, PG, 1h 52m');

  const open = cards.nth(2);
  await expect(open).toContainText('Place to eat');
  await expect(open).toContainText('Open now');
  await expect(open).toContainText('Luigi’s Trattoria');
  await expect(open).toContainText('Italian · $$');
  await expect(open).toHaveAccessibleName(
    'Luigi’s Trattoria, restaurant, open now, Italian, price 2 of 4',
  );
  const closed = cards.nth(4);
  await expect(closed).toContainText('Closed now');
  await expect(closed).toHaveAccessibleName('Bangkok Garden, restaurant, closed now, Thai');

  // Neither a film nor a place to eat can be shared or hidden from its card.
  for (const n of [1, 2, 4]) {
    const item = rows.items('Date night').nth(n);
    await expect(item.getByRole('button')).toHaveCount(0);
    await expect(item.getByRole('link')).toHaveCount(1);
  }
  // A row of events alone is as it was.
  await expect(rows.cards('Free today')).toHaveCount(10);
  for (const href of await rows
    .cards('Free today')
    .evaluateAll((all) => all.map((a) => a.getAttribute('href'))))
    expect(href).toMatch(/^\/e\//);
  expect(await rows.accessibilityIssues()).toEqual([]);
});

test('says a film that has opened is in theatres', async ({ page, rows }) => {
  const opened = { ...dateNight, films: [{ ...dateNight.films![0], release: '2026-07-01' }] };
  await serve(page, { ...carouselDay, carousels: [opened] });
  await rows.open();
  const film = rows.cards('Date night').nth(1);
  await expect(film).toContainText('In theatres');
  await expect(film).toHaveAccessibleName('Winter Lights, film, in theatres, PG, 1h 52m');
});

test('lists every card in turn on the carousel’s own page and counts them', async ({
  page,
  rows,
}) => {
  await serve(page);
  await rows.visit('date-night');
  await expect(rows.title).toHaveText('Date night');
  await expect(rows.main).toContainText('6 to browse');
  await expect(rows.events).toHaveCount(6);
  for (const [i, href] of inOrder.entries())
    await expect(rows.events.nth(i)).toHaveAttribute('href', href);
});

test('opens the film’s page from its card though Today lists no films', async ({ page, rows }) => {
  await serve(page);
  await rows.open();
  await rows.cards('Date night').nth(1).click();
  await expect(page).toHaveURL('/today/films/101?carousel=date-night');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Winter Lights');
});

for (const appearance of [appearances[0], appearances[2]]) {
  test(`fits every card from 320 px in ${appearance.name}`, async ({ page, rows }) => {
    await setView(page, { width: 320, height: 700 }, appearance);
    await serve(page);
    await rows.open();
    await expect(rows.cards('Date night')).toHaveCount(6);
    await rows.expectNoSidewaysScroll();
    await rows.visit('date-night');
    await expect(rows.events).toHaveCount(6);
    await rows.expectNoSidewaysScroll();
    expect(await rows.accessibilityIssues()).toEqual([]);
  });
}
