// Acceptance Test
// Traces to: L2-001, L2-002, L2-082, L2-083, L2-084, L2-085, L2-086
// Description: Welcome keeps the featured event and setup actions usable at every breakpoint.
import { expect, test } from '../fixtures/app';
import { expectNoSidewaysScroll, expectSpaceRules, sizes } from '../fixtures/space';

for (const [width, height] of [...sizes, [576, 844], [992, 768]]) {
  test(`Welcome at ${width}×${height}`, async ({ welcome, page }) => {
    await page.setViewportSize({ width, height });
    await welcome.open();
    await expect(welcome.headline).toHaveCount(1);
    await expect(page).toHaveURL(/\/$/);
    await expect(welcome.featured.getByRole('heading')).toHaveText('Charlie Brown Christmas');
    await expect(welcome.photo).toBeVisible();
    await page.evaluate(() => document.fonts.ready);
    const photo = (await welcome.photo.boundingBox())!;
    const ratio = width >= 992 ? 21 / 9 : width >= 576 ? 16 / 9 : 4 / 3;
    expect(photo.width / photo.height).toBeCloseTo(ratio, 2);
    expect(photo.width).toBeLessThanOrEqual(1280);
    const top = welcome.header.getByRole('button', { name: 'Find events' });
    await expect(top).toBeVisible({ visible: width >= 576 });
    await expect(welcome.footer).toBeVisible({ visible: width < 768 });
    await expect(welcome.findEvents).toHaveClass(/btn--accent/);
    if (width >= 768) {
      const details = (await welcome.featured.locator('.landing__info').boundingBox())!;
      const action = (await welcome.findEvents.boundingBox())!;
      expect(action.width).toBeGreaterThanOrEqual(200);
      expect(action.x).toBeGreaterThanOrEqual(details.x + details.width);
      expect(action.y).toBeLessThan(details.y + details.height);
      expect(action.y + action.height).toBeGreaterThan(details.y);
    }
    await expectSpaceRules(page, {
      content: welcome.main.locator('.landing__inner'),
      action: welcome.findEvents,
      footer: width < 768 ? welcome.footer : undefined,
    });
    if (width === 390) await expectNoSidewaysScroll(page);
  });
}

test('keeps the saved question above the pick with actions for every screen size', async ({
  welcome,
  setup,
  page,
}) => {
  await welcome.open();
  await welcome.start();
  await setup.enter('Maya');
  await expect(page).toHaveURL('/setup/home');
  await welcome.open();
  await expect(welcome.stoppedAt("Who's at home?")).toBeVisible();
  await expect(welcome.featured.getByRole('heading')).toHaveText('Charlie Brown Christmas');
  await expect(welcome.photo).toBeVisible();
  for (const width of [320, 576, 768, 1280]) {
    await page.setViewportSize({ width, height: 800 });
    const heading = welcome.welcomeBack('Maya');
    const fontSize = width < 768 ? 30 : width < 1200 ? 44 : 52;
    await expect(heading).toHaveCSS('font-size', fontSize + 'px');
    expect((await heading.boundingBox())!.y).toBeLessThan((await welcome.photo.boundingBox())!.y);
    const top = welcome.header.getByRole('button');
    await expect(top).toHaveCount(width < 576 ? 0 : 2);
    if (width >= 576) {
      await expect(top.filter({ hasText: 'Start over' })).toHaveClass(/btn--ghost/);
      await expect(top.filter({ hasText: 'Carry on' })).toHaveClass(/btn--accent/);
    }
    await expect(welcome.carryOn).toHaveClass(/btn--primary/);
    await expect(welcome.footer).toBeVisible({ visible: width < 768 });
    if (width < 768) {
      await expect(welcome.carryOn).toBeInViewport();
      await expect(welcome.startOver).toBeInViewport();
    }
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
      width,
    );
  }
  await page.emulateMedia({ colorScheme: 'dark' });
  expect(await welcome.accessibilityIssues()).toEqual([]);
  await welcome.resume();
  await expect(page).toHaveURL('/setup/home');
});

test.describe('a returning household', () => {
  test.use({ complete: true });
  test('goes from / to Today instead of Welcome', async ({ welcome, today, page }) => {
    await welcome.open();
    await expect(today.heading('One good thing today, Ada.')).toBeVisible();
    await expect(page.locator('main.landing')).toHaveCount(0);
  });
});

for (const [width, height] of sizes) {
  test(`Unavailable at ${width}×${height}`, async ({ unavailable, page }) => {
    await page.setViewportSize({ width, height });
    await page.goto(unavailable.path);
    await expect(unavailable.headline).toBeVisible();
    // The message sits in the welcome layout, with Try again as the main button (#45).
    const action = unavailable.tryAgain;
    await expect(action).toHaveClass(/btn--primary/);
    if (width >= 768) {
      const [copy, art] = [
        await page.locator('main.welcome').boundingBox(),
        await page.locator('.welcome-side').boundingBox(),
      ];
      expect(art!.x).toBeGreaterThanOrEqual(copy!.x + copy!.width - 1);
    }
    await expectSpaceRules(page, {
      content: page.locator(width >= 768 ? '.welcome-layout' : 'main.welcome'),
      action,
    });
    if (width === 390) await expectNoSidewaysScroll(page);
  });
}
