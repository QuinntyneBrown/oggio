// Unit Test: design-system component catalog accessibility check. It renders the catalog pages, not an Oggio screen, so it claims no L2 coverage.
import { test, expect, type Page } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
async function openCatalog(page: Page, screen = '') {
  await page.route('http://catalog.test/**', (route) => {
    const asset = new URL(route.request().url()).pathname.slice(1) || 'index.html';
    if (!/^(media\/)?[a-zA-Z0-9_-]+\.(html|css|js|woff2)$/.test(asset)) return route.abort();
    return route.fulfill({ path: 'dist/catalog/browser/' + asset });
  });
  await page.goto('http://catalog.test/#' + screen);
}

for (const width of [390, 1280]) {
  test('catalog accessibility at ' + width, async ({ browser }) => {
    const context = await browser.newContext({
      viewport: { width, height: 860 },
      colorScheme: width === 390 ? 'light' : 'dark',
      reducedMotion: width === 390 ? 'no-preference' : 'reduce',
    });
    for (const screen of [
      '',
      'app',
      'setup',
      'welcome',
      'error',
      'similar-loading',
      'similar-failed',
      'collection',
      'collection-loading',
      'collection-missing',
    ]) {
      const page = await context.newPage();
      const errors: string[] = [];
      page.on('pageerror', (e) => errors.push(e.message));
      await openCatalog(page, screen);
      await expect(page.locator('h1')).toBeVisible();
      await page.evaluate(() => document.fonts.ready);
      expect.soft(errors, screen).toEqual([]);
      expect
        .soft(await page.evaluate(() => document.documentElement.scrollWidth), screen)
        .toBeLessThanOrEqual(width);
      const report = await new AxeBuilder({ page }).analyze();
      expect
        .soft(
          report.violations.map((v) => [v.id, v.nodes.map((n) => n.target)]),
          screen,
        )
        .toEqual([]);
      await page.close();
    }
    await context.close();
  });
}
test('interactive controls and keyboard focus', async ({ page }) => {
  await openCatalog(page);
  const menu = page.getByRole('button', { name: 'Actions', exact: true });
  await menu.focus();
  await page.keyboard.press('ArrowDown');
  await expect(page.getByRole('menuitem').first()).toBeFocused();
  await page.keyboard.press('End');
  await expect(page.getByRole('menuitem').last()).toBeFocused();
  await page.keyboard.press('Escape');
  await expect(menu).toBeFocused();
  const help = page.getByRole('button', { name: 'Help', exact: true });
  await help.focus();
  await expect(help).toHaveAccessibleDescription('More information');
  await page.keyboard.press('Escape');
  await expect(page.locator('.tooltip')).toBeHidden();
  await page.getByRole('button', { name: 'Monday 15 June' }).click();
  await expect(page.getByRole('button', { name: 'Monday 15 June' })).toHaveAttribute(
    'aria-pressed',
    'true',
  );
  const tabs = page.getByRole('tab');
  await tabs.first().focus();
  await page.keyboard.press('ArrowRight');
  await expect(tabs.last()).toBeFocused();
  await expect(page.getByRole('tabpanel')).toHaveText('Sports');
  await page.getByRole('button', { name: 'Person' }).click();
  await expect(page.getByRole('cell').first()).toHaveText('Ada');
  await expect(page.getByLabel('Name', { exact: true })).toHaveValue('Ada');
  await page.getByLabel('Subscribe').check();
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.locator('.toast')).toBeVisible();
  const open = page.getByRole('button', { name: 'Open dialog' });
  await open.click();
  await expect(page.getByRole('dialog')).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(open).toBeFocused();
  // The event page's pieces: change the photo, then open and close the share sheet.
  const second = page.getByRole('button', { name: /^Photo 2/ });
  await second.click();
  await expect(second).toHaveAttribute('aria-pressed', 'true');
  await expect(page.locator('dl dt').filter({ hasText: 'When' })).toBeAttached();
  const share = page.getByRole('button', { name: 'Share this event' });
  await share.click();
  const sheet = page.getByRole('dialog', { name: 'Share this event' });
  await expect(sheet.getByLabel('Link')).toHaveValue('oggio.ca/e/animal-tales-3f9a1c2b4d5e6f70');
  await page.keyboard.press('Escape');
  await expect(sheet).toBeHidden();
  await expect(share).toBeFocused();
});
test('similar events scroll', async ({ page }) => {
  await openCatalog(page);
  const row = page.getByRole('region', { name: 'You may also like' });
  await expect(row.getByRole('button', { name: 'Scroll back' })).toBeDisabled();
  await row.getByRole('button', { name: 'Scroll on' }).click();
  await expect(row.getByRole('button', { name: 'Scroll back' })).toBeEnabled();
});
test('similar events come back after a failure', async ({ page }) => {
  await openCatalog(page, 'similar-failed');
  const row = page.getByRole('region', { name: 'You may also like' });
  await expect(row.getByRole('alert')).toHaveText('We couldn’t load suggestions just now.');
  await row.getByRole('button', { name: 'Try again' }).press('Enter');
  await expect(row.getByRole('link')).toHaveCount(8);
  await expect(row.getByRole('heading')).toBeFocused();
});
