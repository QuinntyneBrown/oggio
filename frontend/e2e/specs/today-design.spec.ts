// Acceptance Test
// Traces to: L2-136, L2-137, L2-139, L2-237
// Description: Today keeps the spacing, text sizes and loading shapes of its design at each width.
import type { Locator, Page } from '@playwright/test';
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
test.use({ complete: true });

const [pick] = day.picks;
const today = {
  ...day,
  picks: [pick, { ...pick, title: 'Lantern Skate Night' }],
  travelLimit: 25,
  travelMode: 'drive',
};
const box = async (part: Locator) => (await part.boundingBox())!;
const middle = async (part: Locator) => {
  const { y, height } = await box(part);
  return y + height / 2;
};

/** Answer Today at once and its rows only when the returned function is called. */
async function serve(page: Page, rows: object | number = carouselDay) {
  let answer!: () => void;
  const held = new Promise<void>((done) => (answer = done));
  await page.route('**/images/missing.jpg', (route) =>
    route.fulfill({
      contentType: 'image/svg+xml',
      body: '<svg xmlns="http://www.w3.org/2000/svg"/>',
    }),
  );
  await page.route('**/api/today', (route) => route.fulfill({ json: today }));
  await page.route('**/api/today/carousels', async (route) => {
    await held;
    return typeof rows === 'number'
      ? route.fulfill({ status: rows, json: {} })
      : route.fulfill({ json: rows });
  });
  return answer;
}

for (const width of [390, 768, 1280]) {
  test.describe(`at ${width}px`, () => {
    test.use({ viewport: { width, height: 900 } });
    const wide = width >= 768;

    test('starts 32 pixels down and sets the picks in the sizes of the design', async ({
      page,
      rows,
    }) => {
      (await serve(page))();
      await rows.open();
      const header = await box(page.getByRole('banner'));
      const title = await box(rows.title);
      expect(title.y - header.y - header.height).toBeCloseTo(32, 0);
      const card = rows.pick('Splash morning');
      const sizes = {
        '.meta': '15px',
        '.where': '16px',
        '.why': '16px',
        '.facts > *': '14px',
      };
      for (const [part, size] of Object.entries(sizes)) {
        await expect(card.locator(part).first(), part).toHaveCSS('font-size', size);
      }
    });

    test('sets "All" and the scroll buttons level with the title', async ({ page, rows }) => {
      (await serve(page))();
      await rows.open();
      for (const name of ['This afternoon', 'Free today']) {
        const title = rows.row(name).getByRole('heading', { level: 3 });
        await expect(title).toHaveCSS('font-size', '19px');
        expect(Math.abs((await middle(title)) - (await middle(rows.all(name))))).toBeLessThan(2);
        if (wide) {
          const forward = rows.arrow(name, 'forward');
          expect(Math.abs((await middle(title)) - (await middle(forward)))).toBeLessThan(2);
          const { width: across, height } = await box(forward);
          expect([across, height]).toEqual([44, 44]);
        }
      }
      // A row with nothing more to show has no "All", and its buttons sit no lower.
      const last = 'Because Leo loves swimming';
      if (wide) {
        const title = rows.row(last).getByRole('heading', { level: 3 });
        const back = await middle(rows.arrow(last, 'back'));
        expect(Math.abs((await middle(title)) - back)).toBeLessThan(2);
      }
    });

    test('ends a row with a tile that keeps to its own place', async ({ page, rows }) => {
      (await serve(page))();
      await rows.open();
      const tiles = { 'Free today': [120, 90], 'This afternoon': wide ? [140, 87.5] : [120, 90] };
      for (const [name, [across, down]] of Object.entries(tiles)) {
        const tile = await box(rows.seeAll(name));
        expect(tile.width, name).toBeCloseTo(across, 0);
        expect(tile.height, name).toBeCloseTo(down, 0);
        const place = await box(rows.items(name).last());
        expect(tile.width, name).toBeLessThanOrEqual(place.width);
      }
    });

    test('holds the place of the rows while they load', async ({ page, rows }) => {
      const answer = await serve(page);
      await rows.open();
      await expect(rows.placeholders).toBeVisible();
      await expect(rows.text('Finding more for today…')).toBeVisible();
      await expect(rows.status).toHaveCount(0);
      const blanks = [];
      for (const n of [0, 1, 2]) blanks.push(await box(rows.blank(n)));
      answer();
      await expect(rows.row('Free today')).toBeVisible();
      for (const [n, name] of ['This afternoon', 'Because Leo loves swimming'].entries()) {
        const card = await box(rows.cardArt(name));
        expect(blanks[n].x).toBeCloseTo(card.x, 0);
        expect(blanks[n].width).toBeCloseTo(card.width, 0);
        expect(blanks[n].height).toBeCloseTo(card.height, 0);
      }
      expect(blanks[2].width).toBe(blanks[1].width);
    });

    test('says the picks are fine when the rows fail', async ({ page, rows }) => {
      (await serve(page, { carousels: null }))();
      await rows.open();
      await expect(rows.section.getByRole('alert')).toHaveText(
        /^\s*We couldn’t load the rest of today\.\s*Your picks above are fine\.\s*$/,
      );
      const message = await box(rows.text('Your picks above are fine.'));
      const retry = await box(rows.section.getByRole('button', { name: 'Try again' }));
      expect(retry.y - message.y - message.height).toBeGreaterThanOrEqual(12);
      const section = await box(rows.section);
      expect(retry.x + retry.width / 2).toBeCloseTo(section.x + section.width / 2, 0);
    });
  });
}
