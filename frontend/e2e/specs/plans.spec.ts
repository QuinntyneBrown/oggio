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

test('keeps the plan update available during pointer and keyboard interaction', async ({
  page,
  home,
}) => {
  await page.clock.install();
  await page.goto('/plans');
  await home.addPlan('Dance');
  await expect(home.plan('Dance')).toBeVisible();
  await home.link('Today').click();
  const notice = page.getByRole('status').filter({ hasText: 'Picks updated' });
  const week = home.link('See week');
  await week.hover();
  await page.clock.runFor(32);
  await page.clock.fastForward(5000);
  await expect(notice).toBeVisible();
  await week.focus();
  await page.mouse.move(0, 0);
  await page.clock.runFor(32);
  await page.clock.fastForward(5000);
  await expect(week).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(home.button('Dismiss')).toBeFocused();
  await page.keyboard.press('Tab');
  await page.clock.runFor(32);
  await page.clock.fastForward(4500);
  await expect(notice).not.toBeVisible({ timeout: 1000 });
});
