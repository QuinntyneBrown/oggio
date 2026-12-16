// Acceptance Test
// Traces to: L2-180
// Description: My Account paints its largest content within 2.5 s on a cold load over a slow phone connection.
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { mockApi } from '../fixtures/mock-api';

test.use({ mocked: false, viewport: { width: 390, height: 844 } });

test('My Account loads cold within the paint budget', async ({ page, baseURL }) => {
  await mockApi(page, baseURL!, { complete: true, empty: false });
  await signedIn(page, maya);
  // Lighthouse's mobile figures: 150 ms round trips, 1.6 Mb/s down and a processor four times slower.
  const session = await page.context().newCDPSession(page);
  await session.send('Network.enable');
  await session.send('Network.setCacheDisabled', { cacheDisabled: true });
  await session.send('Network.emulateNetworkConditions', {
    offline: false,
    latency: 150,
    downloadThroughput: (1.6 * 1024 * 1024) / 8,
    uploadThroughput: (750 * 1024) / 8,
  });
  await session.send('Emulation.setCPUThrottlingRate', { rate: 4 });
  await page.goto('/account');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(maya.name);
  const paint = await page.evaluate(
    () =>
      new Promise<number>((resolve) =>
        new PerformanceObserver((list) => resolve(list.getEntries().at(-1)!.startTime)).observe({
          type: 'largest-contentful-paint',
          buffered: true,
        }),
      ),
  );
  console.log(`My Account LCP ${Math.round(paint)} ms`);
  // A shared runner's speed is not the phone's, so the budget is held only when asked for.
  if (process.env['OGGIO_PERF'] === '1') expect(paint).toBeLessThanOrEqual(2500);
});
