// Acceptance Test
// Traces to: L2-032, L2-035, L2-078
// Description: Every family page's title and section headings have the size, line height and letter spacing of the design.
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/app';
import { signedIn } from '../fixtures/account';
import { day } from '../fixtures/day';
import { freshChoices } from '../fixtures/personalisation';
import { shareApi, storyId } from '../fixtures/share';

test.use({ complete: true });

const widths = [390, 768, 1280] as const;

/** Sizes below MD, from MD and from XL. */
const titles = [
  { path: '/ahead', name: 'Ahead', sizes: [32, 42, 52] },
  { path: '/household', name: 'Household', sizes: [32, 42, 52] },
  { path: '/plans', name: 'Plans', sizes: [32, 42, 52] },
  { path: '/personalisation', name: 'Personalisation', sizes: [32, 42, 42] },
  { path: '/account', name: 'My Account', sizes: [30, 42, 52] },
  { path: '/share/event/' + storyId, name: 'Share', sizes: [30, 40, 40] },
];

/** Line height and letter spacing are shares of the size. */
function type(page: Page, level: 1 | 2) {
  return page.getByRole('heading', { level }).evaluateAll((headings) =>
    headings.map((heading) => {
      const { fontSize, lineHeight, letterSpacing } = getComputedStyle(heading);
      const size = parseFloat(fontSize);
      return {
        size,
        line: +(parseFloat(lineHeight) / size).toFixed(2),
        spacing: +((parseFloat(letterSpacing) || 0) / size).toFixed(3),
      };
    }),
  );
}

for (const { path, name, sizes } of titles) {
  test(`${name} has a calm title at every size`, async ({ page, api }) => {
    void api;
    await signedIn(page);
    await shareApi(page, { available: true });
    await page.route('**/api/personalisation', (route) => route.fulfill({ json: freshChoices }));
    await page.route('**/api/personalisation/preview', (route) =>
      route.fulfill({ json: { count: 0, suggestions: [], excluded: [] } }),
    );
    await page.goto(path);
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    for (const [index, width] of widths.entries()) {
      await page.setViewportSize({ width, height: 900 });
      expect(await type(page, 1), `${width}px`).toEqual([
        { size: sizes[index], line: 1.25, spacing: 0 },
      ]);
    }
    expect((await type(page, 2)).filter(({ spacing }) => spacing !== 0)).toEqual([]);
  });
}

for (const [name, picks] of [
  ['its picks', day.picks],
  ['nothing to suggest', []],
] as const) {
  test(`Today has a tight headline with ${name}`, async ({ page, api, today }) => {
    void api;
    await page.route('**/api/today', (route) => route.fulfill({ json: { ...day, picks } }));
    await today.open();
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    for (const [index, width] of widths.entries()) {
      await page.setViewportSize({ width, height: 900 });
      expect(await type(page, 1), `${width}px`).toEqual([
        { size: [32, 42, 52][index], line: 1.08, spacing: -0.01 },
      ]);
    }
  });
}

test('the titles wrap in full at 320 px with a long name', async ({ page, api, today }) => {
  void api;
  await page.setViewportSize({ width: 320, height: 800 });
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, name: 'Maximiliana-Alexandrina' } }),
  );
  await today.open();
  const heading = page.getByRole('heading', { level: 1 });
  await expect(heading).toBeVisible();
  expect(await heading.evaluate((e) => e.scrollWidth <= e.clientWidth)).toBe(true);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(320);
});
