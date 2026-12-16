// Acceptance Test
// Traces to: L2-075, L2-076, L2-021
// Description: Tabs are named, move focus to the new heading, guard routes and keep legacy privacy links working.
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

test('names each tab and moves focus to the new page heading', async ({ today, page }) => {
  await page.goto('/unknown');
  await expect(page).toHaveURL(today.path);
  await expect(page).toHaveTitle('Today · Oggio');
  await expect(today.heading('One good thing today, Ada.')).toBeVisible();
  for (const tab of ['Ahead', 'Plans', 'Household', 'Today'] as const) {
    await today.nav.tab(tab).press('Enter');
    await expect(page).toHaveTitle(tab + ' · Oggio');
    await expect(today.nav.tab(tab)).toHaveAttribute('aria-current', 'page');
    await expect(today.title).toBeFocused();
    await expect.poll(() => page.evaluate(() => window.scrollY)).toBe(0);
  }
});

test('opens household privacy and preserves legacy links', async ({ today, household, page }) => {
  const { privacy } = household;
  await today.open();
  await today.nav.tab('Household').click();
  await expect(household.headline).toBeVisible();
  await privacy.deleteEverything.click();
  await expect(privacy.confirmDialog).toBeVisible();
  await privacy.cancel.click();
  await expect(privacy.dialog).toBeHidden();
  await expect(privacy.deleteEverything).toBeFocused();
  for (const [old, current] of [
    ['forecast', 'ahead'],
    ['commitments', 'plans'],
  ]) {
    await page.goto('/' + old);
    await expect(page).toHaveURL('/' + current);
  }
});

test('keeps one accessible tab bar and moves it into the Today header at 768px', async ({
  today,
  page,
}) => {
  const { nav } = today;
  await today.open();
  await expect(nav.tabs).toHaveText(['Today', 'Ahead', 'Plans', 'Household']);
  await expect(nav.tab('Today')).toHaveAttribute('aria-current', 'page');
  await expect(nav.brand).toBeVisible();
  await expect(nav.root).toHaveCSS('position', 'fixed');
  await page.keyboard.press('Tab');
  await expect(nav.skipLink).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(nav.content).toBeFocused();
  for (const width of [768, 1199, 1200]) {
    await page.setViewportSize({ width, height: 800 });
    await expect(nav.root).toHaveCSS('position', 'static');
    await expect(nav.rail).toHaveCount(0);
    await expect(page.getByRole('banner').getByRole('navigation')).toHaveCount(1);
    await expect(nav.brand).toHaveAccessibleName('Oggio, Today');
    await expect(nav.brand).toBeVisible();
  }
});
