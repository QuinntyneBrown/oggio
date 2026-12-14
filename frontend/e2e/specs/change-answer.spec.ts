// Acceptance Test
// Traces to: L2-064, L2-065, L2-066, L2-085, L2-086
// Description: Review every applicable answer, edit the saved questions and return to Household.
import { expect } from '@playwright/test';
import { test } from '../fixtures/app';
import { editHousehold, household } from '../fixtures/household';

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

test('reaches both people and their individual questions without replaying setup', async ({
  page,
  home,
}) => {
  const saved = await editHousehold(page);
  await home.link(ottawa[1]).click();
  await expect(home.answer).toHaveValue('Luca');
  await home.link('How old is Luca? 38').click();
  await expect(home.answer).toHaveValue('38');
  await home.enter('39');
  const partner = home.link('Partner Luca, 39 · Live music, Cooking, Cycling');
  await partner.click();
  await home.link('What does Luca love? Live music, Cooking, Cycling').click();
  await expect(home.button('Live music')).toHaveAttribute('aria-pressed', 'true');
  await home.choose('Cooking');
  await expect(home.link('Partner Luca, 39 · Live music, Cycling')).toBeVisible();

  await home.link(ottawa[2]).click();
  await expect(home.answer).toHaveValue('Leo');
  await expect(home.link('What does Leo love? Swimming')).toBeVisible();
  await expect(home.link('Add another child after Leo? Yes')).toBeVisible();
  await expect(home.link('Child 2’s first name Ada')).toBeVisible();
  await expect(home.link('What does Ada love? Science')).toBeVisible();
  await expect(home.link('Add another child after Ada? No')).toBeVisible();
  await home.link('How old is Ada? 5').click();
  await expect(home.answer).toHaveValue('5');
  await home.enter('6');
  await expect(home.link('Children Leo, 8 · Ada, 6')).toBeVisible();
  expect(saved).toEqual([
    ['partner-age', ['39']],
    ['partner-interests', ['Live music', 'Cycling']],
    ['child2-age', ['6']],
  ]);
});

test('changes car availability and the travel limit independently', async ({ page, home }) => {
  const saved = await editHousehold(page);
  await home.link(ottawa[5]).press('Enter');
  await expect(home.button('One')).toHaveAttribute('aria-pressed', 'true');
  await home.choose('Two or more');
  await home.link('Getting about Two or more cars · up to 25 min').press('Enter');
  await home.link('Travel limit 25 min').press('Enter');
  const slider = page.getByRole('slider', { name: "Furthest you'll drive" });
  await slider.press('ArrowLeft');
  await expect(slider).toHaveAttribute('aria-valuetext', '20 minutes');
  await home.go();
  await expect(home.link('Getting about Two or more cars · up to 20 min')).toBeVisible();
  expect(saved).toEqual([
    ['cars', ['Two or more']],
    ['travel', ['20']],
  ]);
});

test('saves, abandons and removes a preference by keyboard, including after reload', async ({
  home,
  page,
}) => {
  const saved = await editHousehold(page);
  const question = home.heading('Does your family follow a faith?');
  await home.link('Faith Catholic').press('Enter');
  await expect(question).toBeFocused();
  await expect(home.button('Catholic')).toHaveAttribute('aria-pressed', 'true');
  await home.button('Catholic').press('Space');
  await expect(home.button('Continue')).toBeDisabled();
  await home.button('Jewish').press('Space');
  await expect(home.button('Catholic')).toHaveAttribute('aria-pressed', 'false');
  await expect(home.button('Jewish')).toHaveAttribute('aria-pressed', 'true');
  expect(await home.accessibilityIssues()).toEqual([]);
  await home.button('Continue').press('Enter');
  await expect(home.heading('Your household')).toBeFocused();
  await expect(home.link('Faith Jewish')).toBeVisible();
  await page.reload();
  await home.link('Faith Jewish').press('Enter');
  await home.button('Christian').press('Space');
  await home.button('Back').press('Enter');
  await expect(home.heading('Your household')).toBeFocused();
  await page.reload();
  await home.link('Faith Jewish').press('Enter');
  await expect(home.button('Jewish')).toHaveAttribute('aria-pressed', 'true');
  await home.button('Skip this question').press('Enter');
  await expect(home.link('Faith Not shared')).toBeVisible();
  await page.reload();
  await home.link('Faith Not shared').press('Enter');
  await expect(home.button('Continue')).toBeDisabled();
  await expect(page.getByRole('button', { pressed: true })).toHaveCount(0);
  expect(saved).toEqual([
    ['faith', ['Jewish']],
    ['faith', []],
  ]);
});

test('abandons the edit with browser Back but restores it on a reload of the same question', async ({
  home,
  page,
}) => {
  const saved = await editHousehold(page);
  await home.link('Faith Catholic').click();
  await home.go('Hindu');
  await page.reload();
  await expect(home.button('Hindu')).toHaveAttribute('aria-pressed', 'true');
  await page.goBack();
  await home.link('Faith Catholic').click();
  await expect(home.button('Catholic')).toHaveAttribute('aria-pressed', 'true');
  expect(saved).toEqual([]);
});
