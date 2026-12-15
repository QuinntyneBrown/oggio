import { expect, type Page, type TestInfo } from '@playwright/test';
import { mkdir, writeFile } from 'node:fs/promises';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

// The offline mock kit declares these typefaces but leaves installation to the viewer.
function font(family: string, slug: string, weights: string) {
  const file = `node_modules/@fontsource-variable/${slug}/files/${slug}-latin-wght-normal.woff2`;
  return `@font-face {font-family:"${family}";font-weight:${weights};src:url(data:font/woff2;base64,${readFileSync(file, 'base64')}) format("woff2")}`;
}
const fonts = font('Fredoka', 'fredoka', '300 700') + font('DM Sans', 'dm-sans', '100 1000');
const mocks = resolve('../docs/mocks');

async function capture(page: Page) {
  await page.evaluate(async () => {
    document.body.getBoundingClientRect();
    await document.fonts.ready;
  });
  return page.screenshot({ fullPage: true, animations: 'disabled' });
}

export const visualOptions = {
  reducedMotion: 'reduce' as const,
  // Paint both pages in full. Reusing partial tiles rounds the edges of pills
  // differently after the app replaces its initial loading state.
  // Use grayscale text on both pages. Linux LCD rendering paints coloured
  // subpixels outside a glyph when the app wraps text and the mock clips it.
  launchOptions: { args: ['--disable-partial-raster', '--disable-lcd-text'] },
};

export async function expectMock(
  page: Page,
  reference: Page,
  file: string,
  info: TestInfo,
  review?: { directory: string; id: string },
) {
  const url = pathToFileURL(resolve(mocks, file));
  url.searchParams.set('chrome', '0');
  await reference.goto(url.toString());
  await reference.addStyleTag({ content: fonts });
  // Today's carousels are designed but not built (L2-135 is a gap). Everything else must match.
  // Remove this line with the first carousel.
  await reference
    .locator('main .browse')
    .evaluateAll((parts) => parts.forEach((part) => part.remove()));
  const [expected, actual] = await Promise.all([capture(reference), capture(page)]);
  if (review) {
    const dir = resolve(mocks, '.cache', review.directory);
    await mkdir(dir, { recursive: true });
    await writeFile(resolve(dir, review.id + '-mock.png'), expected);
    await writeFile(resolve(dir, review.id + '-app.png'), actual);
  }
  if (!expected.equals(actual)) {
    await info.attach('mock', { body: expected, contentType: 'image/png' });
    await info.attach('implementation', { body: actual, contentType: 'image/png' });
  }
  expect(actual.equals(expected), 'Full-page screenshots must match the HTML mock').toBe(true);
}
