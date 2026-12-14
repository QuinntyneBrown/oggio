// Acceptance Test
// Traces to: L2-075, L2-076, L2-021
import { test } from '../fixtures/app';
import { expect } from '@playwright/test';

test.use({ complete: true });

test('names each tab and moves focus to the new page heading', async ({ home, page }) => {
  await page.goto('/unknown');
  await expect(page).toHaveURL('/today');
  await expect(page).toHaveTitle('Today · Oggio');
  await expect(home.heading('One good thing today, Ada.')).toBeVisible();
  for (const tab of ['Ahead', 'Plans', 'Household', 'Today']) {
    await home.link(tab).press('Enter');
    await expect(page).toHaveTitle(tab + ' · Oggio');
    await expect(home.link(tab)).toHaveAttribute('aria-current', 'page');
    await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
    await expect.poll(() => page.evaluate(() => window.scrollY)).toBe(0);
  }
});

test('opens household privacy and preserves legacy links', async ({ home, page }) => {
  await home.open();
  await home.link('Household').click();
  await expect(home.heading('Your household')).toBeVisible();
  await home.go('Delete everything');
  await expect(page.getByRole('dialog', { name: 'Delete your household?' })).toBeVisible();
  await home.go('Cancel');
  await expect(page.getByRole('dialog')).toBeHidden();
  await expect(home.button('Delete everything')).toBeFocused();
  for (const [old, current] of [
    ['forecast', 'ahead'],
    ['commitments', 'plans'],
  ]) {
    await page.goto('/' + old);
    await expect(page).toHaveURL('/' + current);
  }
});

test('keeps one accessible tab bar and moves it to a sidebar at 768px', async ({ home, page }) => {
  await home.open();
  const primary = page.getByRole('navigation', { name: 'Primary' });
  await expect(primary.getByRole('link')).toHaveText(['Today', 'Ahead', 'Plans', 'Household']);
  await expect(home.link('Today')).toHaveAttribute('aria-current', 'page');
  await expect(home.link('Oggio')).toBeVisible();
  await expect(primary).toHaveCSS('position', 'fixed');
  await page.keyboard.press('Tab');
  await expect(home.link('Skip to content')).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.locator('#content')).toBeFocused();
  for (const [width, rail] of [
    [768, 224],
    [1199, 224],
    [1200, 256],
  ]) {
    await page.setViewportSize({ width, height: 800 });
    await expect(primary).toHaveCSS('position', 'static');
    await expect(page.getByRole('complementary')).toHaveCSS('width', rail + 'px');
    await expect(home.link('Oggio')).toBeVisible();
  }
});
