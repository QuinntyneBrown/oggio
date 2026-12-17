// Acceptance Test
// Traces to: L2-078, L2-109
// Description: Brand colours and bundled typefaces match the specification on family screens.
import { expect, test } from '../fixtures/app';
import { test as pages } from '../fixtures/pages';
import { openToday } from '../fixtures/today';

const palette = {
  cream: '#f8f6ff',
  paper: '#efebfc',
  card: '#ffffff',
  line: '#e0daf3',
  ink: '#002b80',
  'ink-soft': '#46557e',
  'ink-faint': '#9aa0bb',
  sun: '#7e2ee9',
  'sun-deep': '#6519c9',
  'sun-wash': '#eee3ff',
  leaf: '#127a45',
  'leaf-wash': '#dcf8e3',
  danger: '#b3261e',
  'danger-wash': '#f9dedb',
};
/** The app's own names for the same colours. */
const aliases = {
  '--cream': palette.cream,
  '--soft': palette.paper,
  '--paper': palette.card,
  '--line': palette.line,
  '--ink': palette.ink,
  '--muted': palette['ink-soft'],
  '--faint': palette['ink-faint'],
  '--sun': palette.sun,
  '--sun-deep': palette['sun-deep'],
  '--sun-wash': palette['sun-wash'],
  '--leaf': palette.leaf,
  '--leaf-wash': palette['leaf-wash'],
  '--error': palette.danger,
  '--danger-wash': palette['danger-wash'],
};

test('resolves every light brand token to its specified value, also on a dark device', async ({
  household,
  page,
}) => {
  await household.useDeviceTheme('dark');
  await page.addInitScript(() => localStorage.setItem('oggio.appearance', 'light'));
  await page.goto('/');
  for (const [name, value] of Object.entries(palette)) {
    expect([name, await household.colour('--palette-' + name)]).toEqual([name, value]);
  }
  for (const [name, value] of Object.entries(aliases)) {
    expect([name, await household.colour(name)]).toEqual([name, value]);
  }
});

for (const width of [390, 1280]) {
  test(`sets Welcome and a setup question in the bundled typefaces at ${width}px`, async ({
    welcome,
    setup,
    page,
  }) => {
    await page.setViewportSize({ width, height: 900 });
    await welcome.open();
    await expect(welcome.heading('Charlie Brown Christmas')).toBeVisible();
    expect(await welcome.fonts()).toEqual(['DM Sans swap', 'Fredoka swap']);
    expect(await welcome.typeProblems()).toEqual([]);
    await welcome.start();
    await setup.waitFor('about');
    await expect(setup.answer).toBeVisible();
    expect(await setup.typeProblems()).toEqual([]);
  });

  pages(
    `sets both picks and their headings in the bundled typefaces at ${width}px`,
    async ({ page, today }) => {
      await page.setViewportSize({ width, height: 900 });
      await openToday(page, 'default');
      await expect(today.heading('Dinosaur dig and Lego build')).toBeVisible();
      expect(await today.typeProblems()).toEqual([]);
    },
  );

  test.describe('completed household', () => {
    test.use({ complete: true });

    test(`sets tabs and a selected answer in the bundled typefaces at ${width}px`, async ({
      today,
      setup,
      page,
    }) => {
      await page.setViewportSize({ width, height: 900 });
      for (const path of ['/today', '/ahead', '/ahead?range=30', '/plans', '/household']) {
        await page.goto(path);
        await expect(today.title).toBeVisible();
        await expect(page.locator('[aria-busy="true"]')).toHaveCount(0);
        expect([path, await today.typeProblems()]).toEqual([path, []]);
      }
      await setup.open('about');
      await setup.radios.first().check();
      await expect(setup.radios.first()).toBeChecked();
      expect(await setup.typeProblems()).toEqual([]);
    });
  });
}
