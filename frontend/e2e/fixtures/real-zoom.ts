import { chromium, expect } from '@playwright/test';
import { mkdir, mkdtemp, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

/** Set by `npm run e2e:zoom`, which repeats the 200% zoom tests with the browser's own zoom. */
export const realZoom = !!process.env['REAL_ZOOM'];

/**
 * A visible 1280 px window in a new profile whose zoom is set to 200%, as a person would set it.
 * The other tests use a 640 px viewport instead, which lays out the same and runs anywhere.
 */
export async function zoomedWindow(baseURL?: string) {
  const profile = await mkdtemp(join(tmpdir(), 'oggio-zoom-'));
  await mkdir(join(profile, 'Default'));
  // Chromium stores zoom as a power of 1.2.
  const level = Math.log(2) / Math.log(1.2);
  await writeFile(
    join(profile, 'Default', 'Preferences'),
    JSON.stringify({ partition: { default_zoom_level: { x: level } } }),
  );
  const context = await chromium.launchPersistentContext(profile, {
    baseURL,
    headless: false,
    viewport: null,
    args: ['--window-size=1280,900'],
  });
  const [page] = context.pages();
  const width = await page.evaluate(() => [outerWidth, innerWidth]);
  expect(width[0], 'window width').toBe(1280);
  expect(Math.abs(width[1] - 640), 'page width at 200%').toBeLessThan(20);
  return {
    context,
    async close() {
      await context.close();
      await rm(profile, { recursive: true, force: true, maxRetries: 5 });
    },
  };
}
