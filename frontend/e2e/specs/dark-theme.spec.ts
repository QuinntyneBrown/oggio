// Acceptance Test
// Traces to: L2-079, L2-080, L2-109
// Description: Dark and Auto paint the same dark palette and logo, and Light restores the original.
import { expect, test } from '../fixtures/app';
import { expectLogo, expectTheme } from '../fixtures/theme';

test.use({ complete: true });

/** The design's night palette, by what each colour is for. */
const night = {
  '--color-bg-canvas': '#001033',
  '--color-bg-surface-raised': '#001033',
  '--color-bg-subtle': '#071a47',
  '--color-bg-surface': '#0c2255',
  '--color-border-default': '#1d3570',
  '--color-fg-default': '#f5f2ff',
  '--color-fg-muted': '#b4bedd',
  '--color-accent': '#f5f2ff',
  '--color-fg-on-accent': '#001033',
  '--color-brand-accent': '#dcb7ff',
  '--color-fg-accent': '#e8cfff',
  '--color-accent-subtle': '#2a1d5e',
  '--color-success-fg': '#54fa77',
  '--color-success-bg': '#0b3a3a',
  '--color-danger-fg': '#ff8c8c',
  '--color-danger-bg': '#3d1433',
  // The app's own names for the page, cards, panels, words and the violet tint.
  '--sky': '#001033',
  '--paper': '#0c2255',
  '--soft': '#071a47',
  '--ink': '#f5f2ff',
  '--muted': '#b4bedd',
  '--line': '#1d3570',
  '--sun-wash': '#2a1d5e',
};

test("resolves the dark roles to the design's night palette", async ({ household }) => {
  await household.useDeviceTheme('dark');
  await household.open();
  const painted = await household.paint(Object.keys(night).map((name) => `var(${name})`));
  const wanted = await household.paint(Object.values(night));
  expect(Object.fromEntries(Object.keys(night).map((name, i) => [name, painted[i]]))).toEqual(
    Object.fromEntries(Object.keys(night).map((name, i) => [name, wanted[i]])),
  );
});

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
