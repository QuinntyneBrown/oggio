import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test.use({ complete: true });
test('switches between week and month', async ({ home }) => {
  await home.open();
  await home.link('Forecast').click();
  await expect(home.days).toHaveCount(7);
  await home.go('30 days');
  await expect(home.days).toHaveCount(30);
  expect(await home.accessibilityIssues()).toEqual([]);
  await home.go('7 days');
  await expect(home.days).toHaveCount(7);
});
