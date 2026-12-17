// Acceptance Test
// Traces to: L2-075, L2-080, L2-082, L2-083, L2-238
// Description: Every app page shares one sticky header from 768 px and one bottom bar below, with the household line in the footer.
import { signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

const tabs = ['Today', 'Ahead', 'Plans', 'Household'] as const;
const pages = ['/ahead', '/plans', '/household', '/account'] as const;
const footerLine = /household/;

for (const path of pages) {
  test(`${path} has the header from 768 px and the bottom bar below`, async ({ today, page }) => {
    const { nav } = today;
    await signedIn(page);
    await page.setViewportSize({ width: 1280, height: 800 });
    await page.goto(path);
    await expect(today.title).toBeVisible();
    await expect(today.accountEntry).toHaveCount(1);
    const header = page.getByRole('banner').filter({ has: nav.brand });
    await expect(nav.rail.getByRole('navigation')).toHaveCount(0);
    await expect(header.getByRole('navigation', { name: 'Primary' })).toBeVisible();
    await expect(nav.brand).toHaveAccessibleName('Oggio, Today');
    await expect(header).toHaveCSS('border-bottom-width', '1px');
    await expect(header).toHaveCSS('position', 'sticky');
    const current = path === '/account' ? today.accountEntry : nav.root.locator('[aria-current]');
    await expect(current).toHaveAttribute('aria-current', 'page');
    await expect(nav.root.locator('[aria-current]')).toHaveCount(path === '/account' ? 0 : 1);
    for (const tab of tabs) {
      const box = (await nav.tab(tab).boundingBox())!;
      expect(box.height).toBeGreaterThanOrEqual(44);
      await expect(nav.tab(tab)).toHaveCSS('padding-left', '16px');
    }
    const footer = page.getByRole('contentinfo');
    await expect(footer).toContainText(footerLine);
    await expect(footer.getByRole('radiogroup', { name: 'Appearance' })).toBeVisible();

    // The header stays at the top while the page scrolls under it.
    await page.setViewportSize({ width: 1280, height: 400 });
    await page.mouse.wheel(0, 2000);
    await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(0);
    expect((await header.boundingBox())!.y).toBe(0);

    await page.setViewportSize({ width: 390, height: 844 });
    await expect(footer).toBeHidden();
    await expect(page.getByRole('banner').getByRole('navigation')).toHaveCount(0);
    await expect(nav.root).toHaveCount(1);
    await expect(nav.root).toHaveCSS('position', 'fixed');
    await expect(nav.brand).toBeVisible();
    expect((await today.tabBar()).labels).toEqual(Array(4).fill('13px'));
  });

  test(`${path} is tabbed from the wordmark to the avatar and then the page`, async ({
    today,
    page,
  }) => {
    await signedIn(page);
    await page.setViewportSize({ width: 1280, height: 800 });
    await page.goto(path);
    await expect(today.accountEntry).toHaveCount(1);
    await page.reload();
    await expect(today.accountEntry).toHaveCount(1);
    await today.nav.skipLink.focus();
    for (const name of ['Oggio, Today', ...tabs, 'My account']) {
      await page.keyboard.press('Tab');
      await expect(page.locator(':focus')).toHaveAccessibleName(name);
    }
    await page.keyboard.press('Tab');
    await expect(today.nav.content.locator(':focus')).toHaveCount(1);
  });
}

test('the wordmark opens Today and focuses its heading', async ({ today, page }) => {
  await page.goto('/household');
  await expect(today.title).toBeVisible();
  await today.nav.brand.press('Enter');
  await expect(page).toHaveURL(today.path);
  await expect(today.title).toBeFocused();
});

test('crossing 768 px keeps the page, the scroll position and focus', async ({ today, page }) => {
  await page.setViewportSize({ width: 800, height: 500 });
  await page.goto('/household');
  const row = page.getByRole('main').getByRole('link').nth(3);
  await row.focus();
  const before = await page.evaluate(() => window.scrollY);
  for (const width of [767, 768]) {
    await page.setViewportSize({ width, height: 500 });
    await expect(row).toBeFocused();
    await expect(today.nav.tab('Household')).toHaveAttribute('aria-current', 'page');
    await expect(page).toHaveURL('/household');
    expect(Math.abs((await page.evaluate(() => window.scrollY)) - before)).toBeLessThan(100);
  }
});

test('the header lines up with the page content', async ({ today, page }) => {
  await page.setViewportSize({ width: 1600, height: 900 });
  for (const path of ['/ahead', '/plans', '/household']) {
    await page.goto(path);
    await expect(today.title).toBeVisible();
    const brand = (await today.nav.brand.boundingBox())!;
    const title = (await today.title.boundingBox())!;
    expect(title.x, path).toBeCloseTo(brand.x, 0);
  }
});

test('from 768 px a message sits 32 px up and is at most 448 px wide', async ({ plans, page }) => {
  await page.setViewportSize({ width: 800, height: 900 });
  await plans.open();
  await plans.addPlan({ name: 'Swim team' });
  await expect(plans.message).toBeVisible();
  await plans.message.hover();
  // The message slides in, so wait for it to settle.
  const gap = async () => {
    const box = (await plans.message.boundingBox())!;
    return Math.round(900 - (box.y + box.height));
  };
  await expect.poll(gap).toBe(32);
  const message = (await plans.message.boundingBox())!;
  expect(message.width).toBeLessThanOrEqual(448);
});

test('on Welcome a message sits 40 px up from 768 px', async ({ account, welcome, page }) => {
  await signedIn(page);
  await page.route('**/api/auth/sign-out', (route) => route.fulfill({ status: 204 }));
  await page.setViewportSize({ width: 800, height: 900 });
  await account.open();
  await account.signOut.click();
  await expect(welcome.signedOut).toBeVisible();
  await page.locator('.toast').hover();
  const gap = async () => {
    const box = (await page.locator('.toast').boundingBox())!;
    return Math.round(900 - (box.y + box.height));
  };
  await expect.poll(gap).toBe(40);
  const message = (await page.locator('.toast').boundingBox())!;
  expect(message.width).toBeLessThanOrEqual(448);
});
