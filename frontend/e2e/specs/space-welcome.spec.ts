// Acceptance Test
// Traces to: L2-001, L2-002, L2-082, L2-083, L2-084, L2-085, L2-086
// Description: Welcome keeps the featured event and setup actions usable at every breakpoint.
import { expect, test } from '../fixtures/app';
import { household } from '../fixtures/household';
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
  await setup.answer.fill('Maya');
  await setup.chooseRadio('Just me');
  await expect(page).toHaveURL('/setup/faith');
  await welcome.open();
  await expect(welcome.stoppedAt('Does your family follow a faith?')).toBeVisible();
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
  await expect(page).toHaveURL('/setup/faith');
});

// Both sides of each breakpoint, and screens wider than the container (L2-084.3).
test('crops the photo and limits the container on first visit at every width', async ({
  welcome,
  page,
}) => {
  await welcome.open();
  await expect(welcome.findEvents).toBeVisible();
  for (const width of [575, 576, 767, 768, 991, 992, 1024, 1200, 1280, 1440, 1920, 2560]) {
    await page.setViewportSize({ width, height: 900 });
    await expect.poll(async () => (await welcome.crop()).loaded).toBe(true);
    const { ratio, fills, fit } = await welcome.crop();
    const wanted = width >= 992 ? 21 / 9 : width >= 576 ? 16 / 9 : 4 / 3;
    expect(ratio, `crop at ${width}px`).toBeCloseTo(wanted, 2);
    expect({ width, fills, fit }).toEqual({ width, fills: true, fit: 'cover' });
    const box = (await welcome.container.boundingBox())!;
    expect(box.width, `container at ${width}px`).toBe(Math.min(width, 1280));
    expect(box.x, `centred at ${width}px`).toBeCloseTo((width - box.width) / 2, 0);
    await expect(welcome.findEvents, `action at ${width}px`).toBeInViewport({ ratio: 1 });
  }
});

for (const name of ['Maya', 'Bartholomew-Alexander Featherstonehaugh']) {
  test(`keeps the heading and both actions usable for ${name}`, async ({ welcome, page }) => {
    const state = household();
    state.next = 'faith';
    state.steps.find((step) => step.key === 'name')!.values = [name];
    await page.route('**/api/household', (route) => route.fulfill({ json: state }));
    await welcome.open();
    const heading = welcome.welcomeBack(name);
    await expect(heading).toBeVisible();
    await expect(welcome.stoppedAt('Does your family follow a faith?')).toBeVisible();
    for (const [width, size] of [
      [320, 30],
      [767, 30],
      [768, 44],
      [1024, 44],
      [1199, 44],
      [1200, 52],
      [1280, 52],
      [1440, 52],
    ] as const) {
      await page.setViewportSize({ width, height: 900 });
      await expect(heading).toHaveCSS('font-size', size + 'px');
      const [title, photo] = [(await heading.boundingBox())!, (await welcome.photo.boundingBox())!];
      expect(title.y + title.height).toBeLessThan(photo.y);
      for (const action of ['Carry on', 'Start over'] as const) {
        for (const button of await welcome.action(action).all()) {
          await expect(button, `${action} at ${width}px`).toBeInViewport({ ratio: 1 });
          await button.focus();
          await expect(button).toBeFocused();
        }
        expect(await welcome.action(action).count()).toBeGreaterThan(0);
      }
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    }
    await welcome.action('Carry on').first().press('Enter');
    await expect(page).toHaveURL('/setup/faith');
  });
}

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
    // One centred column at every width, with Try again as the main button (#45, L2-077).
    const action = unavailable.tryAgain;
    await expect(action).toHaveClass(/btn--primary/);
    await expect(unavailable.headline).toHaveCSS(
      'font-size',
      width < 768 ? '30px' : width < 1200 ? '36px' : '44px',
    );
    for (const part of [unavailable.art, unavailable.headline, action]) {
      const box = (await part.boundingBox())!;
      expect(Math.abs(box.x + box.width / 2 - width / 2)).toBeLessThanOrEqual(1);
    }
    // The one page without the wide-screen gutter rule: its message is centred on purpose.
    await expect(action).toBeInViewport({ ratio: 1 });
    const button = (await action.boundingBox())!;
    expect(Math.round(button.width)).toBe(width < 576 ? width - 40 : 240);
    const picture = (await unavailable.art.boundingBox())!;
    const last = (await unavailable.link('Browse public events').boundingBox())!;
    const above = picture.y;
    const below = height - (last.y + last.height);
    expect(Math.abs(above - below), 'balanced top and bottom').toBeLessThanOrEqual(height * 0.15);
    if (width === 390) await expectNoSidewaysScroll(page);
  });
}
