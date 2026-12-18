// Acceptance Test
// Traces to: L2-138, L2-368
// Description: See every event of one carousel, and come back to the same place on Today.
import type { Page } from '@playwright/test';
import { carouselDay, freeToday } from '../fixtures/carousels';
import { collection, collectionSlug } from '../fixtures/collection';
import { day } from '../fixtures/day';
import { expect, test as app } from '../fixtures/app';
import { appearances, setView } from '../fixtures/reflow';
import { TodayCarouselPage } from '../pages/today-carousel';

const test = app.extend<{ row: TodayCarouselPage }>({
  row: async ({ api, page }, use) => {
    void api;
    await use(new TodayCarouselPage(page));
  },
});

test.use({ complete: true, viewport: { width: 1060, height: 700 } });

async function serve(page: Page) {
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, travelLimit: 25, travelMode: 'drive' } }),
  );
  await page.route('**/api/today/carousels', (route) => route.fulfill({ json: carouselDay }));
  await page.route('**/api/today/carousels/free-today', (route) =>
    route.fulfill({ json: freeToday }),
  );
  await page.route('**/images/missing.jpg', (route) =>
    route.fulfill({ contentType: 'image/jpeg', body: 'not an image' }),
  );
}

test('opens from the count or the last card with every event in order', async ({ page, row }) => {
  await serve(page);
  await row.open();
  for (const open of [() => row.all('Free today'), () => row.seeAll('Free today')]) {
    await open().click();
    await expect(page).toHaveURL('/today/carousels/free-today');
    await expect(row.title).toHaveText('Free today');
    await expect(row.main).toContainText('Nothing to pay at the door');
    await expect(row.main).toContainText('22 events today');
    await expect(row.events).toHaveCount(22);
    await expect(row.events.first()).toHaveAttribute('href', '/e/outing-p0-main-library-p0');
    await expect(row.events.last()).toHaveAttribute('href', '/e/outing-p21-main-library-p21');
    await expect(row.nav.tab('Today')).toHaveAttribute('aria-current', 'page');
    await expect(page).toHaveTitle('Free today · Oggio');
    await row.back.click();
    await expect(page).toHaveURL('/today');
  }
});

for (const how of ['the back link', 'the browser']) {
  test(`returns to the same place and count link by ${how}`, async ({ page, row }) => {
    await serve(page);
    await row.open();
    await row.all('Free today').scrollIntoViewIfNeeded();
    const left = await row.scrolled();
    expect(left).toBeGreaterThan(100);
    await row.all('Free today').click();
    await expect(row.events).toHaveCount(22);
    if (how === 'the browser') await row.goBack();
    else await row.back.click();
    await expect(row.all('Free today')).toBeFocused();
    await expect.poll(() => row.scrolled()).toBe(left);
  });
}

test('moves to the section heading when the row has gone on the way back', async ({
  page,
  row,
}) => {
  await serve(page);
  await row.open();
  await row.all('Free today').click();
  await expect(row.events).toHaveCount(22);
  await page.route('**/api/today/carousels', (route) =>
    route.fulfill({ json: { ...carouselDay, carousels: carouselDay.carousels.slice(0, 2) } }),
  );
  await row.back.click();
  await expect(row.row('Free today')).toHaveCount(0);
  await expect(row.section.getByRole('heading', { level: 2 })).toBeFocused();
});

test('waits, fails, retries without reloading and reads a filled title', async ({ page, row }) => {
  let release!: () => void;
  const held = new Promise<void>((done) => (release = done));
  let calls = 0;
  await serve(page);
  await page.route('**/api/today/carousels/because-you-saved', async (route) => {
    if (++calls > 1)
      return route.fulfill({ json: { ...freeToday, title: 'Because you saved Swim' } });
    await held;
    return route.fulfill({ json: {} });
  });
  await row.visit('because-you-saved');
  await expect(row.pending).toBeVisible();
  await expect(row.pending.locator('.placeholder')).toHaveCount(10);
  release();
  await expect(row.main).toContainText('We couldn’t load these events.');
  await row.main.getByRole('button', { name: 'Try again' }).click();
  await expect(row.title).toHaveText('Because you saved Swim');
  await expect(page).toHaveTitle('Because you saved Swim · Oggio');
  expect(calls).toBe(2);
});

test('says this weekend for the weekend row', async ({ page, row }) => {
  await serve(page);
  await page.route('**/api/today/carousels/this-weekend', (route) =>
    route.fulfill({ json: { ...freeToday, title: 'This weekend', weekend: true } }),
  );
  await row.visit('this-weekend');
  await expect(row.main).toContainText('22 events this weekend');
});

test.describe('a row that is gone', () => {
  test.use({ mocked: false });
  test('says nothing is left and leads back', async ({ page }) => {
    const row = new TodayCarouselPage(page);
    await page.route('**/api/household', (route) =>
      route.fulfill({ json: { next: null, returnToHousehold: false, steps: [] } }),
    );
    await page.route('**/api/today/carousels/paused', (route) => route.fulfill({ status: 404 }));
    await row.visit('paused');
    await expect(row.title).toHaveText('Nothing left here today.');
    await expect(row.events).toHaveCount(0);
    await expect(row.backToToday).toHaveAttribute('href', '/today');
  });

  test('names the weekend when the weekend row has gone', async ({ page }) => {
    const row = new TodayCarouselPage(page);
    await page.route('**/api/household', (route) =>
      route.fulfill({ json: { next: null, returnToHousehold: false, steps: [] } }),
    );
    await page.route('**/api/today/carousels/this-weekend', (route) =>
      route.fulfill({ status: 404 }),
    );
    await row.visit('this-weekend');
    await expect(row.title).toHaveText('Nothing left here this weekend.');
    await expect(row.backToToday).toBeVisible();
  });

  test('asks nothing of a browser with no household', async ({ page }) => {
    const row = new TodayCarouselPage(page);
    const asked: string[] = [];
    await page.route('**/api/**', (route) => {
      asked.push(new URL(route.request().url()).pathname);
      return route.fulfill({ status: 401 });
    });
    await row.visit('free-today');
    await expect(page).toHaveURL('/');
    expect(asked.filter((path) => path.startsWith('/api/today'))).toEqual([]);
  });
});

for (const appearance of appearances) {
  test(`lays the grid out at every width in ${appearance.name}`, async ({ page, row }) => {
    await serve(page);
    await setView(page, { width: 320, height: 700 }, appearance);
    await row.visit('free-today');
    await expect(row.events).toHaveCount(22);
    for (const [width, columns] of [
      [320, 2],
      [640, 3],
      [1060, 4],
      [1440, 5],
    ]) {
      await setView(page, { width, height: 700 }, appearance);
      await expect.poll(() => row.columns()).toBe(columns);
      await row.expectNoSidewaysScroll();
    }
    expect(await row.accessibilityIssues()).toEqual([]);
  });
}

for (const appearance of appearances) {
  test(`All shows dates and keeps the collection link in ${appearance.name}`, async ({
    page,
    row,
  }) => {
    await setView(page, { width: 320, height: 720 }, appearance);
    await serve(page);
    const source = { ...freeToday, title: 'Summer outings', collectionSlug, unfiltered: true };
    source.events = source.events.map((item) => ({ ...item, start: '2026-07-18T11:00:00-04:00' }));
    await page.route('**/api/today/carousels/free-today', (route) =>
      route.fulfill({ json: source }),
    );
    await page.route('**/api/collections/' + collectionSlug, (route) =>
      route.fulfill({ json: collection }),
    );
    await row.visit('free-today');
    await expect(row.events).toHaveCount(22);
    await expect(row.main).toContainText('22 events');
    await expect(row.main).not.toContainText('22 events today');
    await expect(row.events.last()).toContainText('Jul 18');
    await row.expectNoSidewaysScroll();
    expect(await row.accessibilityIssues()).toEqual([]);
    await row.title.getByRole('link').click();
    await expect(page).toHaveURL('/c/' + collectionSlug);
  });
}

test('a published concert without a feed listing has no broken event link or travel estimate', async ({
  page,
  row,
}) => {
  const concert = {
    ...freeToday.events[0],
    id: 'charlie-brown-christmas',
    title: 'Charlie Brown Christmas',
    minutes: null,
    price: null,
    cost: 'From $16.37',
    url: '',
  };
  await page.route('**/api/today/carousels/concerts', (route) =>
    route.fulfill({ json: { ...freeToday, unfiltered: true, count: 1, events: [concert] } }),
  );
  await row.visit('concerts');
  await expect(row.main).toContainText('Charlie Brown Christmas');
  await expect(row.main).toContainText('From $16.37');
  await expect(row.main).not.toContainText('null min');
  await expect(row.events).toHaveCount(0);
});
