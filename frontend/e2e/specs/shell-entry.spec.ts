// Acceptance Test
// Traces to: L2-173, L2-174, L2-239
// Description: The header's right slot carries Today's date and then the avatar, whose rings mark the current page and hover, and nothing moves when a session ends.
import type { Locator, Page } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { household } from '../fixtures/household';

test.use({ complete: true });

const widths = [320, 390, 768, 1280] as const;
const date = /^(Sun|Mon|Tues|Wednes|Thurs|Fri|Satur)day \d{1,2} [A-Z][a-z]+$/;
const slotDate = (page: Page) => page.locator('.local-date');

/** A theme colour as the browser computes it. */
const colour = (page: Page, value: string) =>
  page.evaluate((value) => {
    const probe = document.body.appendChild(document.createElement('i'));
    probe.style.color = value;
    const computed = getComputedStyle(probe).color;
    probe.remove();
    return computed;
  }, value);
const ring = (avatar: Locator) => avatar.evaluate((el) => getComputedStyle(el).boxShadow);

for (const width of widths) {
  test(`at ${width} px only Today shows the date, just before the avatar`, async ({
    today,
    page,
  }) => {
    await signedIn(page);
    await page.setViewportSize({ width, height: 844 });
    await today.open();
    const slot = slotDate(page);
    await expect(slot).toHaveText(date);
    await expect(slot).toHaveCSS('font-size', '15px');
    await expect(slot).toHaveCSS('color', await colour(page, 'var(--color-fg-muted)'));
    const text = (await slot.boundingBox())!;
    expect(text.height, 'one line').toBeLessThan(30);
    const entry = (await today.accountEntry.boundingBox())!;
    expect(entry.x).toBeGreaterThanOrEqual(text.x + text.width);
    expect(entry.x + entry.width).toBeLessThanOrEqual(width);
    for (const tab of ['Ahead', 'Plans', 'Household'] as const) {
      await today.nav.tab(tab).click();
      await expect(page).toHaveURL('/' + tab.toLowerCase());
      await expect(page.getByRole('banner').filter({ has: today.nav.brand })).not.toContainText(
        /day \d/,
      );
      await expect(today.accountEntry).toHaveCount(1);
    }
  });
}

for (const width of [390, 1280]) {
  test(`at ${width} px the avatar rings mark My Account and hover`, async ({ today, page }) => {
    await signedIn(page);
    await page.setViewportSize({ width, height: 844 });
    await today.open();
    const avatar = today.accountEntry.locator('og-account-avatar');
    await expect(today.accountEntry).not.toHaveAttribute('aria-current');
    await page.mouse.move(0, 0);
    expect(await ring(avatar)).toBe('none');
    const accent = await colour(page, 'var(--color-focus-ring)');
    const half = await colour(page, 'color-mix(in srgb, var(--color-focus-ring) 50%, transparent)');
    const gap = await colour(page, 'var(--color-focus-ring-offset)');
    await today.accountEntry.hover();
    await expect.poll(() => ring(avatar)).toBe(`${gap} 0px 0px 0px 2px, ${half} 0px 0px 0px 4px`);
    await today.accountEntry.click();
    await expect(page).toHaveURL('/account');
    await page.mouse.move(0, 0);
    await expect.poll(() => ring(avatar)).toBe(`${gap} 0px 0px 0px 2px, ${accent} 0px 0px 0px 4px`);
  });
}

test('from 768 px the footer switch comes last in the keyboard order', async ({ today, page }) => {
  await signedIn(page);
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.goto('/household');
  await expect(today.accountEntry).toHaveCount(1);
  await today.accountEntry.focus();
  const footer = today.nav.footer;
  const places: string[] = [];
  for (let i = 0; i < 40; i++) {
    await page.keyboard.press('Tab');
    const place = await page.evaluate(() => {
      const at = document.activeElement!;
      if (at.closest('.page-footer')) return 'footer';
      return at.closest('#content') ? 'page' : 'elsewhere';
    });
    places.push(place);
    if (place === 'footer') break;
  }
  expect(places.at(-1)).toBe('footer');
  expect(places.slice(0, -1).every((place) => place === 'page')).toBe(true);
  await expect(footer.getByRole('radio', { name: 'Auto' })).toBeFocused();
});

test.describe('when the session ends elsewhere', () => {
  // The refused account read is expected, so these keep their own household mock.
  test.use({ mocked: false });

  test.beforeEach(async ({ page }) => {
    await page.route('**/api/household', (route) => route.fulfill({ json: household(true) }));
  });

  for (const width of [390, 1280]) {
    for (const path of ['/today', '/plans']) {
      test(`at ${width} px nothing in the header moves when the session ends on ${path}`, async ({
        today,
        page,
        context,
      }) => {
        let ended = false;
        await signedIn(page, maya, (route) =>
          ended ? route.fulfill({ status: 401, json: {} }) : route.fulfill({ json: maya }),
        );
        await page.setViewportSize({ width, height: 844 });
        await page.goto(path);
        await expect(today.accountEntry).toHaveCount(1);
        await expect(today.title).toBeVisible();
        const places = () =>
          Promise.all(
            [today.nav.brand, today.nav.tabs.first(), today.title].map((item) =>
              item.boundingBox(),
            ),
          );
        const before = await places();
        const dated = path === '/today' ? await slotDate(page).boundingBox() : null;
        // Another window of this browser signs out.
        ended = true;
        const other = await context.newPage();
        await other.goto('/privacy');
        await other.evaluate(() => new BroadcastChannel('oggio-account').postMessage(null));
        await expect(today.accountEntry).toHaveCount(0);
        await expect(today.accountAvatar).toHaveCount(0);
        await expect(page).toHaveURL(path);
        await expect(today.title).toBeVisible();
        expect(await places()).toEqual(before);
        if (dated) expect(await slotDate(page).boundingBox()).toEqual(dated);
      });
    }
  }
});
