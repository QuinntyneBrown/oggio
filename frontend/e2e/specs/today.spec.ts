import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test.use({ complete: true });
test('sees the verified pick with a source and personal reason', async ({ home }) => {
  await home.open();
  await expect(home.heading('Splash morning')).toBeVisible();
  await expect(home.plan('Verified today')).toBeVisible();
  await expect(home.plan('Mia loves swimming.')).toBeVisible();
  await expect(home.link('View source')).toHaveAttribute('href', 'https://example.org/pool');
});
test.describe('quiet days', () => {
  test.use({ empty: true });
  test('explains when there are no picks', async ({ home }) => {
    await home.open();
    await expect(home.heading('Nothing great today')).toBeVisible();
  });
});
