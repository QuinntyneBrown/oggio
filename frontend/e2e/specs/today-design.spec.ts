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
      // The compact strip: facts at 12, the title at 18 and the place at 14 pixels.
      const sizes = {
        '.facts': '12px',
        '.title': '18px',
        '.where': '14px',
      };
      for (const [part, size] of Object.entries(sizes)) {
        await expect(card.locator(part).first(), part).toHaveCSS('font-size', size);
      }
    });

    test('sets See all by the title and the edge buttons over the posters', async ({
      page,
      rows,
    }) => {
      (await serve(page))();
      await rows.open();
      for (const name of ['This afternoon', 'Free today']) {
        const title = rows.row(name).getByRole('heading', { level: 3 });
        await expect(title).toHaveCSS('font-size', wide ? '24px' : '20px');
        const see = await box(rows.all(name));
        const heading = await box(title);
        // "See all" sits at the right of the title's line (L2-136 criterion 2).
        expect(see.y).toBeLessThan(heading.y + heading.height);
        expect(see.x).toBeGreaterThan(heading.x + heading.width);
        const forward = rows.arrow(name, 'forward');
        if (wide) {
          const { width: across, height } = await box(forward);
          expect([across, height]).toEqual([40, 40]);
          // Its middle is 38% down the cards (criterion 6).
          const cards = await box(rows.list(name).locator('..'));
          const { y } = await box(forward);
          expect((y + 20 - cards.y) / cards.height).toBeCloseTo(0.38, 1);
        } else await expect(forward).toBeHidden();
      }
    });

    test('gives each poster its share of the row', async ({ page, rows }) => {
      (await serve(page))();
      await rows.open();
      const [across, gap] = width >= 992 ? [5.25, 20] : width >= 576 ? [3.25, 16] : [2.2, 12];
      const name = 'Free today';
      const first = await box(rows.items(name).nth(0));
      const second = await box(rows.items(name).nth(1));
      expect(second.x - first.x - first.width).toBeCloseTo(gap, 0);
      const list = rows.list(name);
      const inner = await list.evaluate((el) => {
        const style = getComputedStyle(el);
        return el.clientWidth - parseFloat(style.paddingLeft) - parseFloat(style.paddingRight);
      });
      const gaps = across === 2.2 ? gap : across === 3.25 ? 2 * gap : 4 * gap;
      expect(first.width).toBeCloseTo((inner - gaps) / across, 0);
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
