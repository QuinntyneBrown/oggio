// Acceptance Test
// Traces to: L2-080, L2-109
// Description: A stored appearance applies before the app boots and overrides the device preference.
import { expect, test } from '@playwright/test';

for (const [stored, device, scheme] of [
  ['dark', 'light', 'dark'],
  ['light', 'dark', 'light'],
  [null, 'dark', 'dark'],
  ['purple', 'light', 'light'],
] as const) {
  test(`paints ${scheme} with ${stored ?? 'nothing'} stored on a ${device} device`, async ({
    page,
  }) => {
    await page.emulateMedia({ colorScheme: device });
    if (stored) {
      await page.addInitScript((value) => localStorage.setItem('oggio.appearance', value), stored);
    }
    // Without the app bundle, whatever is applied was applied by the document head.
    await page.route('**/main-*.js', (route) => route.abort());
    await page.goto('/');
    await expect(page.locator('html')).toHaveCSS('color-scheme', scheme);
  });
}
