// Acceptance Test
// Traces to: L2-338
// Description: The link in a collection's email opens a page that names the collection and never the address, stops it only when asked, and leads back to the collection while it is published.
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/app';
import { accessibilityIssues } from '../pages/screen';

async function link(page: Page, slug: string | null) {
  const stopped: string[] = [];
  await page.route('**/api/unsubscribe?*', (route) =>
    route.fulfill({ json: { kind: 'collection', name: 'Summer by the Water', slug } }),
  );
  await page.route('**/unsubscribe?*', (route) => {
    if (route.request().method() !== 'POST') return route.fallback();
    stopped.push(new URL(route.request().url()).searchParams.get('t')!);
    return route.fulfill({ status: 200 });
  });
  return stopped;
}

for (const [width, colorScheme] of [
  [320, 'light'],
  [1440, 'dark'],
] as const) {
  test(`a collection link asks first and stops only when told, at ${width} px ${colorScheme}`, async ({
    page,
  }) => {
    await page.setViewportSize({ width, height: 800 });
    await page.emulateMedia({ colorScheme });
    const stopped = await link(page, 'summer-by-the-water');
    await page.goto('/unsubscribe?t=signed');
    const title = page.getByRole('heading', { level: 1 });
    const main = page.getByRole('main');
    await expect(title).toHaveText('Stop Summer by the Water emails?');
    await expect(
      main.getByText(
        'You’ll stop getting Summer by the Water updates. Other Oggio emails don’t change.',
      ),
    ).toBeVisible();
    await expect(page.getByRole('link', { name: 'Keep them' })).toHaveAttribute(
      'href',
      '/c/summer-by-the-water',
    );
    await expect(main).not.toContainText('@');
    expect(stopped).toEqual([]);
    expect(await accessibilityIssues(page)).toEqual([]);

    await page.getByRole('button', { name: 'Stop emails' }).click();
    await expect(title).toHaveText('You won’t get Summer by the Water emails any more');
    await expect(title).toBeFocused();
    await expect(main.getByText('Changed your mind?')).toBeVisible();
    await expect(
      page.getByRole('link', { name: 'Sign up again on the collection page' }),
    ).toHaveAttribute('href', '/c/summer-by-the-water');
    await expect(page.getByRole('link', { name: 'Open Oggio' })).toHaveAttribute('href', '/');
    await expect(page.getByRole('link', { name: 'Open My Account' })).toHaveCount(0);
    expect(stopped).toEqual(['signed']);
    expect(await accessibilityIssues(page)).toEqual([]);
  });
}

test('a collection that is no longer published offers no way back to it', async ({ page }) => {
  await link(page, null);
  await page.goto('/unsubscribe?t=signed');
  await expect(page.getByRole('link', { name: 'Keep them' })).toHaveAttribute('href', '/');
  await page.getByRole('button', { name: 'Stop emails' }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(
    'You won’t get Summer by the Water emails any more',
  );
  await expect(page.getByRole('main')).not.toContainText('Changed your mind?');
});
