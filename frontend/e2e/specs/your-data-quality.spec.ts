// Acceptance Test
// Traces to: L2-220, L2-221, L2-222
// Description: Your data and its dialog line up, stand still under reduced motion, keep nothing personal in storage and cost an anonymous family nothing.
import type { Locator, Page } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

test.use({ complete: true, mocked: false });

const pendingAt = '2026-06-13T13:42:00Z';

async function account(page: Page, status: 'none' | 'pending' | 'failed' = 'none') {
  const account = {
    ...maya,
    export: { status, requestedAt: status === 'none' ? null : pendingAt },
  };
  await signedIn(page, account, (route) =>
    route.request().method() === 'DELETE'
      ? new Promise<void>(() => {})
      : route.fulfill({ json: account }),
  );
}

const section = (page: Page) => page.getByRole('region', { name: 'Your data' });
const download = (page: Page) => section(page).getByRole('button', { name: 'Download my data' });
const close = (page: Page) => section(page).getByRole('button', { name: 'Delete account' });
const axe = async (page: Page) => {
  const { default: AxeBuilder } = await import('@axe-core/playwright');
  expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
};

test('on a phone the download text lines up with the section and each action has its own line', async ({
  page,
}) => {
  await account(page);
  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto('/account');
  const title = (await section(page).getByRole('heading').boundingBox())!;
  const icon = (await download(page).locator('svg').boundingBox())!;
  expect(Math.abs(icon.x - title.x)).toBeLessThanOrEqual(1);
  const first = (await download(page).boundingBox())!;
  const second = (await close(page).boundingBox())!;
  expect(second.y).toBeGreaterThan(first.y + first.height);
  expect(Math.abs(second.x - title.x)).toBeLessThanOrEqual(1);
  expect(second.width).toBeLessThan(300);
  for (const box of [first, second]) expect(box.height).toBeGreaterThanOrEqual(44);
});

test('Tab goes from the download to deletion, and both keys open the question', async ({
  page,
}) => {
  await account(page);
  await page.goto('/account');
  await download(page).focus();
  await page.keyboard.press('Tab');
  await expect(close(page)).toBeFocused();
  for (const key of ['Enter', 'Space']) {
    await page.keyboard.press(key);
    await expect(page.getByRole('alertdialog')).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(close(page)).toBeFocused();
  }
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`busy states stand still and pass axe in ${colorScheme}`, async ({ page }) => {
    await account(page);
    await page.route('**/api/account/export', () => {});
    await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
    await page.goto('/account');
    await download(page).click();
    const busy = section(page).getByRole('button', { name: /Requesting/ });
    await expect(busy).toContainText('…Requesting…');
    await expect(busy.locator('.data__spinner')).toBeHidden();
    expect(await page.evaluate(() => document.getAnimations().length)).toBe(0);
    await axe(page);
    await close(page).click();
    const dialog = page.getByRole('alertdialog');
    expect(await page.evaluate(() => document.getAnimations().length)).toBe(0);
    await axe(page);
    await dialog.getByRole('button', { name: 'Delete account' }).click();
    await expect(dialog.getByRole('button', { name: /Deleting/ })).toBeVisible();
    await axe(page);
  });

  test(`a failed export passes axe in ${colorScheme}`, async ({ page }) => {
    await account(page, 'failed');
    await page.emulateMedia({ colorScheme });
    await page.goto('/account');
    await expect(section(page).getByRole('alert')).toBeVisible();
    await axe(page);
  });
}

// L2-220 criterion 7.
test('nothing about the account is kept in storage, the address or the title', async ({ page }) => {
  await account(page);
  await page.goto('/account');
  await close(page).click();
  await page.getByRole('alertdialog').getByRole('button', { name: 'Delete account' }).click();
  const kept = await page.evaluate(() =>
    JSON.stringify([{ ...localStorage }, { ...sessionStorage }, location.href, document.title]),
  );
  expect(kept).not.toMatch(/maya|rossi|[0-9a-f]{8}-[0-9a-f]{4}/i);
});

// L2-222 criterion 5.
test('a family with no account makes none of these calls', async ({ page }) => {
  const calls: string[] = [];
  page.on('request', (request) => {
    if (new URL(request.url()).pathname.startsWith('/api/account')) calls.push(request.url());
  });
  await page.route('**/api/**', (route) => route.fulfill({ status: 404, json: {} }));
  for (const path of ['/', '/today', '/plans', '/household']) {
    await page.goto(path);
    await page.waitForLoadState('networkidle');
  }
  expect(calls).toEqual([]);
});

// L2-222 criteria 2 and 4: busy within 100 ms of the press, measured in the page.
test('both actions show they are busy within 100 ms', async ({ page }) => {
  await account(page);
  await page.route('**/api/account/export', () => {});
  await page.goto('/account');
  const busyAfter = (button: Locator) =>
    button.evaluate(
      (node) =>
        new Promise<number>((resolve) => {
          const host = node.getRootNode() as Document;
          const pressed = performance.now();
          const look = () =>
            host.querySelector('[aria-busy="true"]')
              ? resolve(performance.now() - pressed)
              : requestAnimationFrame(look);
          (node as HTMLButtonElement).click();
          look();
        }),
    );
  expect(await busyAfter(download(page))).toBeLessThan(100);
  await page.reload();
  await close(page).click();
  const confirm = page.getByRole('alertdialog').getByRole('button', { name: 'Delete account' });
  expect(await busyAfter(confirm)).toBeLessThan(100);
});
