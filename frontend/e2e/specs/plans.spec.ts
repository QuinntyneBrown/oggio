import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test.use({ complete: true });
test('adds a Saturday lesson', async ({ home }) => {
  await home.open();
  await home.link('Commitments').click();
  await home.addPlan('Swimming');
  await expect(home.plan('Swimming')).toBeVisible();
  await expect(home.activity).toHaveValue('');
  expect(await home.accessibilityIssues()).toEqual([]);
});
