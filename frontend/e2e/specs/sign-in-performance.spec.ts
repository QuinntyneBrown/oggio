// Acceptance Test
// Traces to: L2-168, L2-098
// Description: Cold account visits fetch the lazy page early, add at most 6 KB gzip and never need a Google script or a phone photo.
import { gzipSync } from 'node:zlib';
import { expect, test } from '../fixtures/pages';
import { SignInPage } from '../pages/sign-in';

for (const mode of ['sign-in', 'sign-up'] as const) {
  test(`${mode} starts its own small module with the document`, async ({ page, baseURL }) => {
    const screen = new SignInPage(page);
    await screen.serve();
    await page.route('**/api/home-pick', (route) =>
      route.fulfill({
        json: {
          image: '/api/home-pick/photo/river',
          title: 'River walk',
          location: 'River Park, Toronto',
          when: '10 AM',
          cost: 'Free',
        },
      }),
    );
    let finishPhoto!: () => void;
    const waiting = new Promise<void>((resolve) => (finishPhoto = resolve));
    await page.route('**/api/home-pick/photo/**', async (route) => {
      await waiting;
      await route.fulfill({ path: '../docs/mocks/assets/admin/p1.jpg' });
    });
    await page.setViewportSize({ width: 991, height: 780 });
    const scripts = new Map<string, Promise<Buffer>>();
    const external: string[] = [];
    const photos: string[] = [];
    page.on('response', (response) => {
      if (response.request().resourceType() === 'script')
        scripts.set(response.url(), response.body());
    });
    page.on('request', (request) => {
      if (new URL(request.url()).origin !== baseURL) external.push(request.url());
      if (request.resourceType() === 'image') photos.push(request.url());
    });

    await screen.open(mode);
    await expect(screen.google).toBeEnabled();
    expect(photos).toEqual([]);
    const modules = await page
      .locator('link[rel=modulepreload]')
      .evaluateAll((links) => links.map((link) => (link as HTMLLinkElement).href));
    const extra = [...scripts.keys()].filter((url) => !/\/(main-[\w-]+|appearance)\.js$/.test(url));
    expect(extra.length).toBeGreaterThan(0);
    expect(modules).toEqual(expect.arrayContaining(extra));
    expect(external).toEqual([]);
    const sizes = await Promise.all(
      extra.map(async (url) => gzipSync((await scripts.get(url))!).length),
    );
    expect(sizes.reduce((sum, size) => sum + size, 0)).toBeLessThanOrEqual(6000);

    await page.setViewportSize({ width: 992, height: 780 });
    await expect(screen.aside).toBeVisible();
    await expect
      .poll(() => photos)
      .toEqual([baseURL + '/api/home-pick/photo/river?width=448&height=800']);
    const image = screen.aside.locator('img');
    const slot = (await image.boundingBox())!;
    expect(Math.round(slot.width)).toBe(424);
    expect(slot.height).toBe(748);
    finishPhoto();
    await image.evaluate((img: HTMLImageElement) => img.decode());
    expect(await image.boundingBox()).toEqual(slot);
    await expect(screen.aside).toHaveAttribute('aria-hidden', 'true');
  });
}
