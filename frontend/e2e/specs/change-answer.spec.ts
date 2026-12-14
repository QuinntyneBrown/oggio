// Acceptance Test
// Traces to: L2-064, L2-065, L2-066, L2-085, L2-086
// Description: Review every applicable answer, edit the saved questions and return to Household.
import { expect } from '@playwright/test';
import { test } from '../fixtures/app';
import { editHousehold, household } from '../fixtures/household';
import { expectMock, visualOptions } from '../fixtures/visual';

test.use(visualOptions);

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
  const mock = solo ? 'edge' : 'default';
  test(`matches the ${mock} Household mock`, async ({ page, context }, info) => {
    const reference = await context.newPage();
    for (const tab of [page, reference]) {
      await tab.setViewportSize(solo ? { width: 320, height: 680 } : { width: 1280, height: 900 });
      await tab.emulateMedia({ colorScheme: solo ? 'dark' : 'light' });
    }
    await editHousehold(page, household(solo));
    await expect(page.getByRole('heading', { name: 'Your household' })).toBeVisible();
    await expectMock(page, reference, `pages/household/${mock}.html`, info);
  });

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
    await expect(home.plan("Change an answer and tomorrow's picks follow.")).toBeVisible();
    await expect(page.getByRole('main').getByRole('link')).toHaveCount(rows.length);
    for (const row of rows) {
      await page.keyboard.press('Tab');
      await expect(home.link(row)).toBeFocused();
    }
    await page.keyboard.press('Tab');
    await expect(home.button('Delete everything')).toBeFocused();
    await expect(page.getByRole('region', { name: 'Your data' })).toContainText(
      "There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them.",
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
  await home.link('Getting about Two or more cars · up to 120 min').click();
  await home.link('Travel limit 120 min').click();
  const slider = page.getByRole('slider');
  await expect(slider).toHaveValue('60');
  await expect(slider).toHaveAccessibleDescription(
    /Your saved limit is 120 minutes.*to 60 minutes/,
  );
  await slider.press('ArrowLeft');
  await expect(slider).toHaveAccessibleDescription(/Continue changes it to 55 minutes/);
  await home.go('Back');
  await expect(home.link('Getting about Two or more cars · up to 120 min')).toBeVisible();
});

test('requires a first name and updates the You row on the first successful save', async ({
  page,
  home,
}) => {
  const saved = await editHousehold(page);
  await home.link('You Maya').click();
  await home.enter('  ');
  await expect(page.getByRole('alert')).toContainText(
    'Add your first name so we know what to call you.',
  );
  expect(saved).toEqual([]);
  await home.enter('Nora');
  await expect(home.link('You Nora')).toBeVisible();
  await page.reload();
  await expect(home.link('You Nora')).toBeVisible();
  await home.link(ottawa[1]).click();
  await home.answer.clear();
  await expect(home.button('Continue')).toBeDisabled();
  await home.go('Back');
  await expect(home.link(ottawa[1])).toBeVisible();
  expect(saved).toEqual([['name', ['Nora']]]);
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

test('warns before removing people and discards only their drafts after saving', async ({
  page,
  home,
}) => {
  const state = household();
  const saved = await editHousehold(page, state, () => {
    state.steps = state.steps.filter((step) => !step.key.startsWith('partner-'));
  });
  await page.evaluate(() => {
    sessionStorage.setItem('draft.partner-name', '["Lou"]');
    sessionStorage.setItem('draft.child2-age', '["6"]');
  });
  const drafts = () =>
    page.evaluate(() =>
      Object.keys(sessionStorage)
        .filter((key) => key.startsWith('draft.'))
        .sort(),
    );
  const warning = page.getByRole('status').filter({ hasText: 'under Everyone' });
  await home.link(ottawa[2]).click();
  await home.link('Add another child after Leo? Yes').click();
  await page.getByRole('radio', { name: 'No' }).check();
  await expect(warning).toContainText('the children listed after Leo');
  await home.go('Back');
  await expect(home.link(ottawa[2])).toBeVisible();
  expect(await drafts()).toEqual(['draft.child2-age', 'draft.partner-name']);
  expect(saved).toEqual([]);

  await home.link(ottawa[1]).click();
  await home.link("Who's at home? Me, a partner and kids").click();
  const choose = (name: string) => page.getByRole('radio', { name, exact: true }).check();
  await choose('Just me');
  await expect(warning).toContainText('your partner and children');
  await choose('Me and a partner');
  await expect(warning).toContainText('for your children.');
  await choose('Me, a partner and kids');
  await expect(warning).toHaveCount(0);
  await choose('Me and my kids');
  await expect(warning).toContainText('for your partner.');
  expect(await home.accessibilityIssues()).toEqual([]);
  await home.go();
  await expect(home.heading('Your household')).toBeFocused();
  await expect(home.link(ottawa[1])).toHaveCount(0);
  await expect(home.link(ottawa[2])).toBeVisible();
  expect(await drafts()).toEqual(['draft.child2-age']);
  expect(saved).toEqual([['home', ['Me and my kids']]]);
});

test('changes car availability and the travel limit independently', async ({ page, home }) => {
  const saved = await editHousehold(page);
  await home.link(ottawa[5]).press('Enter');
  await expect(page.getByRole('radio', { name: 'One', exact: true })).toBeChecked();
  await home.chooseRadio('Two or more');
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

test('keeps a saved point after clearing a reloaded draft and allows a move', async ({
  page,
  home,
}) => {
  const state = household();
  const location = state.steps.find((step) => step.key === 'location')!;
  const ottawaPoint = location.values;
  const saved = await editHousehold(page, state, () => {
    if (location.values?.[0] === 'M5V 3L9') {
      state.placeName = 'Toronto';
      location.values = ['43.65', '-79.38', 'America/Toronto'];
    }
  });
  await home.link(ottawa[4]).press('Enter');
  const city = page.getByRole('textbox', { name: 'City or postal code' });
  await expect(city).toHaveAttribute('placeholder', 'Saved location');
  await expect(city).toHaveAttribute('autocomplete', 'postal-code');
  await expect(city).toHaveValue('');
  await expect(home.button('Continue')).toBeEnabled();
  expect(await home.accessibilityIssues()).toEqual([]);
  await city.fill('Toronto');
  await page.reload();
  await expect(city).toHaveValue('Toronto');
  await city.clear();
  await home.go();
  await home.link(ottawa[4]).click();
  await home.enter('M5V 3L9');
  await expect(home.link('Where you live Toronto')).toBeVisible();
  await page.reload();
  await home.link('Where you live Toronto').click();
  await expect(city).toHaveValue('');
  await expect(city).toHaveAttribute('placeholder', 'Saved location');
  expect(saved).toEqual([
    ['location', ottawaPoint],
    ['location', ['M5V 3L9']],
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

test('collects new child details in order, gates picks and resumes back to Household', async ({
  home,
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 680 });
  const state = household(true);
  const child = household().steps.filter((step) => step.key.startsWith('child1-'));
  const later = state.steps.slice(2);
  const saved = await editHousehold(page, state, () => {
    const next = child.shift();
    state.next = next?.key ?? null;
    state.returnToHousehold = !!next;
    if (next?.kind === 'name') state.steps = state.steps.slice(0, 2);
    if (next) state.steps.push({ ...next, values: null });
    else state.steps.push(...later);
  });
  await home.link(toronto[0]).click();
  await home.link("Who's at home? Just me").click();
  await expect(home.heading("Who's at home?")).toBeFocused();
  await expect(page.getByRole('radio')).toHaveCount(4);
  const back = await home.button('Back').boundingBox();
  const progress = await page.getByRole('progressbar').boundingBox();
  expect(back!.x + back!.width).toBeLessThan(progress!.x);
  expect(await home.accessibilityIssues()).toEqual([]);
  const solo = page.getByRole('radio', { name: 'Just me' });
  await expect(solo).toBeChecked();
  await solo.press('ArrowDown');
  await page.keyboard.press('ArrowDown');
  await expect(page.getByRole('radio', { name: 'Me and my kids' })).toBeChecked();
  await home.go();
  await expect(home.heading('What’s your child’s first name?')).toBeFocused();
  await home.enter('Leo');
  await expect(home.heading('How old is Leo?')).toBeFocused();
  await page.goto('/today');
  await expect(page).toHaveURL('/setup/child1-age');
  await expect(page.getByRole('navigation', { name: 'Primary' })).toHaveCount(0);
  await home.enter('8');
  await expect(home.heading('What does Leo love?')).toBeFocused();
  await home.choose('Swimming');
  await expect(home.heading('Add another child?')).toBeFocused();
  await home.chooseRadio('No');
  await expect(home.heading('Your household')).toBeFocused();
  await expect(home.link('Children Leo, 8')).toBeVisible();
  await expect(home.link('Where you live Toronto')).toBeVisible();
  expect(saved).toEqual([
    ['home', ['Me and my kids']],
    ['child1-name', ['Leo']],
    ['child1-age', ['8']],
    ['child1-interests', ['Swimming']],
    ['child1-more', ['No']],
  ]);
});
