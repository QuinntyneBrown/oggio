// Acceptance Test
// Traces to: L2-032, L2-033, L2-035, L2-039
import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test.use({ complete: true, colorScheme: 'dark', viewport: { width: 1060, height: 800 } });
test('sees the verified pick with a source and personal reason', async ({ home }) => {
  await home.open();
  await expect(home.heading('One good thing today, Ada.')).toBeVisible();
  await expect(home.plan('Saturday 11 July')).toBeVisible();
  await expect(home.heading('Splash morning')).toBeVisible();
  await expect(home.plan('Verified today')).toBeVisible();
  await expect(home.page.getByText('Why it fits: Mia loves swimming.')).toBeVisible();
  await expect(home.page.locator('og-pick-art')).toHaveCSS('aspect-ratio', '16 / 8');
  await expect(
    home.link('See the listing for Splash morning (opens in a new tab)'),
  ).toHaveAttribute('href', 'https://example.org/pool');
  expect(await home.accessibilityIssues()).toEqual([]);
});
test.describe('quiet days', () => {
  test.use({ empty: true });
  test('explains when there are no picks', async ({ home }) => {
    await home.open();
    await expect(home.heading('Nothing great today')).toBeVisible();
  });
});
