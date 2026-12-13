// Acceptance Test
// Traces to: L2-032, L2-033, L2-034, L2-035, L2-036, L2-037, L2-073, L2-074,
// L2-038, L2-078, L2-079, L2-080, L2-082, L2-083, L2-084, L2-085, L2-086
import { expect, test, type Page } from '@playwright/test';
import { mkdir, writeFile } from 'node:fs/promises';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { messages, openToday, states } from '../fixtures/today';
import { Home } from '../pages/home';

// The offline mock kit declares these typefaces but leaves installation to the viewer.
function font(family: string, slug: string, weights: string) {
  const file = `node_modules/@fontsource-variable/${slug}/files/${slug}-latin-wght-normal.woff2`;
  return `@font-face {font-family:"${family}";font-weight:${weights};src:url(data:font/woff2;base64,${readFileSync(file, 'base64')}) format("woff2")}`;
}
const fonts = font('Fredoka', 'fredoka', '300 700') + font('DM Sans', 'dm-sans', '100 1000');
const mocks = resolve('../docs/mocks');
const review = process.env['TODAY_REVIEW'];
const viewports = review
  ? [
      [320, 680],
      [360, 780],
      [390, 844],
      [575, 820],
      [576, 820],
      [600, 900],
      [640, 450], // 1280 × 900 at 200% zoom
      [767, 900],
      [768, 900],
      [800, 1024],
      [844, 390],
      [991, 800],
      [992, 800],
      [1024, 768],
      [1199, 900],
      [1200, 900],
      [1280, 900],
      [1440, 1000],
      [1600, 1000],
      [1920, 1080],
    ]
  : [
      [360, 780],
      [1280, 900],
    ];

async function capture(page: Page) {
  await page.evaluate(async () => {
    document.body.getBoundingClientRect();
    await document.fonts.ready;
  });
  return page.screenshot({ fullPage: true, animations: 'disabled' });
}

test.use({
  reducedMotion: 'reduce',
  // Paint both pages in full. Reusing partial tiles rounds the edges of pills
  // differently after the app replaces its initial loading state.
  launchOptions: { args: ['--disable-partial-raster'] },
});

for (const state of states) {
  for (const [width, height] of viewports) {
    for (const theme of ['light', 'dark'] as const) {
      if (!review && theme !== (width === 360 ? 'light' : 'dark')) continue;
      const id = `${state}-${width}-${theme}`;
      test(id, async ({ page, context }, testInfo) => {
        const reference = await context.newPage();
        for (const tab of [page, reference]) {
          await tab.setViewportSize({ width, height });
          await tab.emulateMedia({ colorScheme: theme });
        }
        const folder = messages.some((kind) => state === kind)
          ? 'notifications/today-toast'
          : 'pages/today';
        const url = pathToFileURL(resolve(mocks, folder, state + '.html'));
        url.searchParams.set('chrome', '0');
        await reference.goto(url.toString());
        await reference.addStyleTag({ content: fonts });
        await openToday(page, state);
        const [expected, actual] = await Promise.all([capture(reference), capture(page)]);
        if (review) {
          const dir = resolve(mocks, '.cache/today-review');
          await mkdir(dir, { recursive: true });
          await writeFile(resolve(dir, id + '-mock.png'), expected);
          await writeFile(resolve(dir, id + '-app.png'), actual);
        }
        if (!expected.equals(actual)) {
          await testInfo.attach('mock', { body: expected, contentType: 'image/png' });
          await testInfo.attach('implementation', { body: actual, contentType: 'image/png' });
        }
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
        expect(actual.equals(expected), 'Full-page screenshots must match the HTML mock').toBe(
          true,
        );
        if (width === 360 || width === 1280) {
          expect(await new Home(page).accessibilityIssues()).toEqual([]);
        }
      });
    }
  }
}
