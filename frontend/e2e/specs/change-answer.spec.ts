// Acceptance Test
// Traces to: L2-064, L2-065, L2-066, L2-085, L2-086
// Description: Review every applicable answer, edit the saved questions and return to Household.
import { expect } from '@playwright/test';
import { test } from '../fixtures/app';
import { household } from '../fixtures/household';

test.use({ reducedMotion: 'reduce' });

const ottawa = [
  'You Maya',
  'Partner Luca, 38 · Live music, Cooking, Cycling',
  'Children Leo, 8 · Ada, 5',
  'Faith Catholic',
  'Where you live Ottawa',
  'Getting about One car · up to 25 min',
];
const toronto = [
  'You Anastasia-Marguerite',
  'Faith Not shared',
  'Where you live Toronto',
  'Getting about No car · up to 20 min',
];

for (const solo of [false, true]) {
  test(`one keyboard stop per row for ${solo ? 'one person' : 'a family'}`, async ({
    home,
    page,
  }) => {
    const state = household(solo);
    const rows = solo ? toronto : ottawa;
    await page.route('**/api/household', (route) => route.fulfill({ json: state }));
    await home.open();
    await home.link('Household').press('Enter');
    await expect(home.heading('Your household')).toBeFocused();
    await expect(home.plan('Change an answer and tomorrow’s picks follow.')).toBeVisible();
    await expect(page.getByRole('main').getByRole('link')).toHaveCount(rows.length);
    for (const row of rows) {
      await page.keyboard.press('Tab');
      await expect(home.link(row)).toBeFocused();
    }
    await page.keyboard.press('Tab');
    await expect(home.button('Delete everything')).toBeFocused();
    await expect(page.getByRole('region', { name: 'Your data' })).toContainText(
      'There’s no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them.',
    );
    for (const width of [320, 640, 768, 1280]) {
      await page.setViewportSize({ width, height: 780 });
      await page.emulateMedia({ colorScheme: width === 320 || width === 768 ? 'light' : 'dark' });
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      expect(await home.accessibilityIssues()).toEqual([]);
    }
  });
}

test('shows unbroken names and the effective limit even for a legacy household', async ({
  home,
  page,
}) => {
  const state = household(true);
  const name = 'W'.repeat(40);
  state.steps.find((step) => step.key === 'name')!.values = [name];
  state.steps.find((step) => step.key === 'travel')!.values = ['60'];
  state.steps.find((step) => step.key === 'cars')!.values = ['Two or more'];
  state.travelLimit = 120;
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  await page.setViewportSize({ width: 320, height: 680 });
  await page.goto('/household');
  await expect(home.link('Getting about Two or more cars · up to 120 min')).toBeVisible();
  const text = home.link('You ' + name).getByText(name);
  expect(await text.evaluate((el) => el.scrollWidth <= el.clientWidth)).toBe(true);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(320);
});
