// Acceptance Test
// Traces to: L2-079, L2-080, L2-109
// Description: Dark and Auto paint the same dark palette and logo, and Light restores the original.
import { expect, test } from '../fixtures/app';
import { expectLogo, expectTheme } from '../fixtures/theme';

test.use({ complete: true });

test('paints every brand colour for Dark, Auto and Light, and follows the device', async ({
  household,
}) => {
  await household.useDeviceTheme('light');
  await household.open();
  await expectTheme(household, 'light');
  await household.radio('Dark').check();
  await expectTheme(household, 'dark');
  await household.page.reload();
  await expect(household.radio('Dark')).toBeChecked();
  await expectTheme(household, 'dark');
  await household.radio('Auto').check();
  await expectTheme(household, 'light');
  await household.useDeviceTheme('dark');
  await expectTheme(household, 'dark');
  await household.radio('Light').check();
  await expectTheme(household, 'light');
  await household.radio('Auto').check();
  await household.useDeviceTheme('light');
  await expectTheme(household, 'light');
});

for (const width of [390, 1280]) {
  test(`shows the night logo in every family header at ${width}px`, async ({ today, page }) => {
    await page.setViewportSize({ width, height: 900 });
    await today.useDeviceTheme('dark');
    for (const path of ['/today', '/ahead', '/plans', '/household']) {
      await page.goto(path);
      await expect(today.title).toBeVisible();
      await expectLogo(today, 'dark');
    }
  });

  test.describe('first visit', () => {
    test.use({ complete: false });

    test(`shows the night logo on Welcome and in setup at ${width}px`, async ({
      welcome,
      setup,
      page,
    }) => {
      await page.setViewportSize({ width, height: 900 });
      await welcome.useDeviceTheme('dark');
      await welcome.open();
      await expect(welcome.findEvents).toBeVisible();
      await expectLogo(welcome, 'dark');
      await welcome.start();
      await expect(setup.answer).toBeVisible();
      if (width >= 992) await expectLogo(setup, 'dark');
    });
  });
}
