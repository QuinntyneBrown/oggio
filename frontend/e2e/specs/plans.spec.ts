// Acceptance Test
// Traces to: L2-025, L2-038, L2-049
import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test.use({ complete: true });
test('adds a Saturday lesson', async ({ home }) => {
  await home.open();
  await home.link('Plans').click();
  await home.page.getByLabel('Where').fill('Ottawa');
  await home.addPlan('Swimming');
  await expect(home.plan('Swimming')).toBeVisible();
  await expect(home.plan('Ada · Ottawa')).toBeVisible();
  await expect(home.activity).toHaveValue('');
  expect(await home.accessibilityIssues()).toEqual([]);
  await home.link('Today').click();
  await expect(home.plan('Picks updated around your plans.')).toBeVisible();
  await home.link('See week').click();
  await expect(home.page).toHaveURL('/ahead');
});
