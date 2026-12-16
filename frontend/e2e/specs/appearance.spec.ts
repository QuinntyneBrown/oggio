// Acceptance Test
// Traces to: L2-080, L2-087, L2-109
// Description: The visitor chooses a theme; it applies everywhere, is remembered and is erased
// with the household.
import type { Locator, Page } from '@playwright/test';
import { expect, test } from '../fixtures/app';
import { editHousehold } from '../fixtures/household';

const root = (page: Page) => page.locator('html');
const stored = (page: Page) => page.evaluate(() => localStorage.getItem('oggio.appearance'));
const group = (scope: Page | Locator) => scope.getByRole('radiogroup', { name: 'Appearance' });
const radio = (scope: Page | Locator, name: 'Light' | 'Dark' | 'Auto') =>
  group(scope).getByRole('radio', { name, exact: true });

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

test.describe('completed household', () => {
  test.use({ complete: true });

  test('reaches the footer switch on a landscape phone', async ({ household, page }) => {
    await page.setViewportSize({ width: 844, height: 390 });
    await editHousehold(page);
    await expect(household.headline).toBeVisible();
    const footer = group(page.getByRole('contentinfo'));
    await footer.scrollIntoViewIfNeeded();
    await expect(footer).toBeInViewport({ ratio: 1 });
  });

  test('switches from the Today footer, remembers it and follows the device on Auto', async ({
    today,
    page,
  }) => {
    await page.setViewportSize({ width: 1280, height: 800 });
    await page.emulateMedia({ colorScheme: 'light' });
    await today.open();
    const rail = page.getByRole('contentinfo');
    await expect(radio(rail, 'Auto')).toBeChecked();
    await radio(rail, 'Dark').check();
    await expect(root(page)).toHaveCSS('color-scheme', 'dark');
    expect(await today.accessibilityIssues()).toEqual([]);
    await page.reload();
    await expect(radio(rail, 'Dark')).toBeChecked();
    await expect(root(page)).toHaveCSS('color-scheme', 'dark');
    // The arrow keys move the choice along the group.
    await radio(rail, 'Dark').press('ArrowRight');
    await expect(radio(rail, 'Auto')).toBeChecked();
    expect(await stored(page)).toBeNull();
    await expect(root(page)).toHaveCSS('color-scheme', 'light');
    await page.emulateMedia({ colorScheme: 'dark' });
    await expect(root(page)).toHaveCSS('color-scheme', 'dark');
  });

  test('offers the worded switch on Household and forgets it on delete', async ({
    household,
    welcome,
    page,
  }) => {
    await household.open();
    const section = page.getByRole('region', { name: 'Appearance' });
    await expect(section).toContainText('Auto follows this device’s setting.');
    await expect(group(page)).toHaveCount(1);
    const above = await section.boundingBox();
    const below = await household.yourData.boundingBox();
    expect(above!.y).toBeLessThan(below!.y);
    for (const choice of ['Dark', 'Light'] as const) {
      await radio(section, choice).check();
      await expect(root(page)).toHaveCSS('color-scheme', choice.toLowerCase());
      expect(await household.accessibilityIssues()).toEqual([]);
    }
    await household.privacy.eraseHousehold();
    await expect(welcome.deleted).toBeVisible();
    expect(await stored(page)).toBeNull();
    await expect(root(page)).not.toHaveAttribute('data-theme');
  });
});

test('offers the switch beside the setup steps from LG only', async ({ welcome, setup, page }) => {
  await page.setViewportSize({ width: 1280, height: 800 });
  await welcome.open();
  await welcome.start();
  await radio(setup.aside, 'Dark').check();
  await expect(root(page)).toHaveCSS('color-scheme', 'dark');
  expect(await setup.accessibilityIssues()).toEqual([]);
  await page.setViewportSize({ width: 390, height: 844 });
  await expect(group(page)).toBeHidden();
});

test.describe('narrow side column', () => {
  test.use({ complete: true });

  for (const width of [320, 390, 575, 992, 1024, 1200, 1280]) {
    test(`keeps the worded switch inside its section at ${width}`, async ({ household, page }) => {
      await page.setViewportSize({ width, height: 800 });
      await household.open();
      const section = page.getByRole('region', { name: 'Appearance' });
      const [outer, inner] = [await section.boundingBox(), await group(section).boundingBox()];
      expect(inner!.x + inner!.width).toBeLessThanOrEqual(outer!.x + outer!.width + 1);
      // Full width on XS.
      if (width < 576) expect(Math.abs(inner!.width - outer!.width)).toBeLessThan(2);
    });
  }
});
