// Acceptance Test
// Traces to: L2-064, L2-065, L2-066, L2-085, L2-086
// Description: Review every applicable answer, edit the saved questions and return to Household.
import { expect, test } from '../fixtures/app';
import { editHousehold, household as saved } from '../fixtures/household';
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
  // The mock comparison routes the API itself, without the mocked API's fixed clock.
  test.describe(() => {
    test.use({ mocked: false });
    // The original size, then the four review sizes of the layout shells (#23, #25).
    const viewports = [
      solo ? [320, 680] : [1280, 900],
      [390, 844],
      [768, 1024],
      [1024, 768],
      [1440, 900],
    ] as const;
    for (const [width, height] of viewports) {
      const suffix = width === (solo ? 320 : 1280) ? '' : ` at ${width}×${height}`;
      test(`matches the ${mock} Household mock${suffix}`, async ({
        page,
        context,
        household,
      }, info) => {
        const reference = await context.newPage();
        for (const tab of [page, reference]) {
          await tab.setViewportSize({ width, height });
          await tab.emulateMedia({ colorScheme: solo ? 'dark' : 'light' });
        }
        await editHousehold(page, saved(solo));
        await expect(household.headline).toBeVisible();
        await expectMock(page, reference, `pages/household/${mock}.html`, info);
      });
    }
  });

  test(`one keyboard stop per row for ${solo ? 'one person' : 'a family'}`, async ({
    today,
    household,
    page,
  }) => {
    const state = saved(solo);
    const rows = solo ? toronto : ottawa;
    await page.route('**/api/household', (route) => route.fulfill({ json: state }));
    await today.open();
    await today.nav.tab('Household').press('Enter');
    await expect(household.headline).toBeFocused();
    await expect(household.intro).toBeVisible();
    await expect(household.rows).toHaveCount(rows.length);
    for (const row of rows) {
      await page.keyboard.press('Tab');
      await expect(household.row(row)).toBeFocused();
    }
    await page.keyboard.press('Tab');
    await expect(page.getByRole('radio', { name: 'Auto', exact: true })).toBeFocused();
    await page.keyboard.press('Tab');
    await expect(household.privacy.deleteEverything).toBeFocused();
    await expect(household.yourData).toContainText(
      "There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them.",
    );
    for (const width of [320, 640, 768, 1280]) {
      await page.setViewportSize({ width, height: 780 });
      await page.emulateMedia({ colorScheme: width === 320 || width === 768 ? 'light' : 'dark' });
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      expect(await household.accessibilityIssues()).toEqual([]);
    }
  });
}

test('shows unbroken names and the effective limit even for a legacy household', async ({
  household,
  setup,
  page,
}) => {
  const state = saved(true);
  const name = 'W'.repeat(40);
  state.steps.find((step) => step.key === 'name')!.values = [name];
  state.steps.find((step) => step.key === 'travel')!.values = ['60'];
  state.steps.find((step) => step.key === 'cars')!.values = ['Two or more'];
  state.travelLimit = 120;
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  await page.setViewportSize({ width: 320, height: 680 });
  await household.open();
  const travel = household.row('Getting about Two or more cars · up to 120 min');
  await expect(travel).toBeVisible();
  const text = household.row('You ' + name).getByText(name);
  expect(await text.evaluate((el) => el.scrollWidth <= el.clientWidth)).toBe(true);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(320);
  await travel.click();
  await setup.related('Travel limit 120 min').click();
  const slider = setup.slider();
  await expect(slider).toHaveValue('60');
  await expect(slider).toHaveAccessibleDescription(
    /Your saved limit is 120 minutes.*to 60 minutes/,
  );
  await slider.press('ArrowLeft');
  await expect(slider).toHaveAccessibleDescription(/Continue changes it to 55 minutes/);
  await setup.back.click();
  await expect(travel).toBeVisible();
});

test('requires a first name and updates the You row on the first successful save', async ({
  page,
  household,
  setup,
}) => {
  const changes = await editHousehold(page);
  await household.row('You Maya').click();
  await setup.enter('  ');
  await expect(setup.alert).toContainText('Add your first name so we know what to call you.');
  expect(changes).toEqual([]);
  await setup.enter('Nora');
  await expect(household.row('You Nora')).toBeVisible();
  await page.reload();
  await expect(household.row('You Nora')).toBeVisible();
  await household.row(ottawa[1]).click();
  await setup.answer.clear();
  await expect(setup.continue).toBeDisabled();
  await setup.back.click();
  await expect(household.row(ottawa[1])).toBeVisible();
  expect(changes).toEqual([['name', ['Nora']]]);
});

test('reaches both people and their individual questions without replaying setup', async ({
  page,
  household,
  setup,
}) => {
  const changes = await editHousehold(page);
  await household.row(ottawa[1]).click();
  await expect(setup.answer).toHaveValue('Luca');
  await setup.related('How old is Luca? 38').click();
  await expect(setup.answer).toHaveValue('38');
  await setup.enter('39');
  await household.row('Partner Luca, 39 · Live music, Cooking, Cycling').click();
  await setup.related('What does Luca love? Live music, Cooking, Cycling').click();
  await expect(setup.option('Live music')).toHaveAttribute('aria-pressed', 'true');
  await setup.choose('Cooking');
  await expect(household.row('Partner Luca, 39 · Live music, Cycling')).toBeVisible();

  await household.row(ottawa[2]).click();
  await expect(setup.answer).toHaveValue('Leo');
  await expect(setup.related('What does Leo love? Swimming')).toBeVisible();
  await expect(setup.related('Add another child after Leo? Yes')).toBeVisible();
  await expect(setup.related('Child 2’s first name Ada')).toBeVisible();
  await expect(setup.related('What does Ada love? Science')).toBeVisible();
  await expect(setup.related('Add another child after Ada? No')).toBeVisible();
  await setup.related('How old is Ada? 5').click();
  await expect(setup.answer).toHaveValue('5');
  await setup.enter('6');
  await expect(household.row('Children Leo, 8 · Ada, 6')).toBeVisible();
  expect(changes).toEqual([
    ['partner-age', ['39']],
    ['partner-interests', ['Live music', 'Cycling']],
    ['child2-age', ['6']],
  ]);
});

test('switches between saved answers without saving drafts or exposing coordinates', async ({
  page,
  household,
  setup,
}) => {
  const changes = await editHousehold(page);
  await household.row(ottawa[2]).click();
  await setup.answer.fill('Unsaved');
  const others = page.getByRole('navigation', { name: 'Other answers' });
  await expect(others.getByRole('link', { name: /^Children / })).toHaveCount(0);
  await expect(others).not.toContainText('45.42');
  await setup.related('Where you live Ottawa').press('Enter');
  await expect(setup.place).toHaveAttribute('placeholder', 'Saved location');
  await page.setViewportSize({ width: 992, height: 768 });
  const field = await setup.place.boundingBox();
  const locate = await setup.useMyLocation.boundingBox();
  expect(locate!.y).toBeGreaterThan(field!.y + field!.height);
  await expect(others.getByRole('link', { name: /^Where you live / })).toHaveCount(0);
  await setup.related('Children Leo, Ada').press('Enter');
  await expect(setup.answer).toHaveValue('Leo');
  await setup.related('Travel limit 25 min').press('Enter');
  await expect(setup.slider()).toHaveValue('25');
  await setup.back.click();
  await expect(household.headline).toBeFocused();
  expect(changes).toEqual([]);
});

test('omits absent people and skipped answers and keeps a saved point private', async ({
  page,
  household,
  setup,
}) => {
  const state = saved(true);
  state.placeName = null;
  await editHousehold(page, state);
  await household.row(toronto[0]).click();
  const others = page.getByRole('navigation', { name: 'Other answers' });
  await expect(others.getByRole('link')).toHaveCount(4);
  await expect(setup.related('Where you live Saved location')).toBeVisible();
  await expect(others).not.toContainText('43.65');
  await expect(others).not.toContainText('America/Toronto');
  await expect(others).not.toContainText(/Partner|Children|Faith/);
});

test('warns before removing people and discards only their drafts after saving', async ({
  page,
  household,
  setup,
}) => {
  const state = saved();
  const changes = await editHousehold(page, state, () => {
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
  const warning = setup.removalWarning;
  await household.row(ottawa[2]).click();
  await setup.related('Add another child after Leo? Yes').click();
  await setup.radio('No').check();
  await expect(warning).toContainText('the children listed after Leo');
  await setup.back.click();
  await expect(household.row(ottawa[2])).toBeVisible();
  expect(await drafts()).toEqual(['draft.child2-age', 'draft.partner-name']);
  expect(changes).toEqual([]);

  await household.row(ottawa[1]).click();
  await setup.related("Who's at home? Me, a partner and kids").click();
  const choose = (name: string) => setup.radio(name).check();
  await choose('Just me');
  await expect(warning).toContainText('your partner and children');
  await choose('Me and a partner');
  await expect(warning).toContainText('for your children.');
  await choose('Me, a partner and kids');
  await expect(warning).toHaveCount(0);
  await choose('Me and my kids');
  await expect(warning).toContainText('for your partner.');
  expect(await setup.accessibilityIssues()).toEqual([]);
  await setup.next();
  await expect(household.headline).toBeFocused();
  await expect(household.row(ottawa[1])).toHaveCount(0);
  await expect(household.row(ottawa[2])).toBeVisible();
  expect(await drafts()).toEqual(['draft.child2-age']);
  expect(changes).toEqual([['home', ['Me and my kids']]]);
});

test('changes car availability and the travel limit independently', async ({
  page,
  household,
  setup,
}) => {
  const changes = await editHousehold(page);
  await household.row(ottawa[5]).press('Enter');
  await expect(setup.radio('One')).toBeChecked();
  await setup.chooseRadio('Two or more');
  await household.row('Getting about Two or more cars · up to 25 min').press('Enter');
  await setup.related('Travel limit 25 min').press('Enter');
  const slider = setup.slider("Furthest you'll drive");
  await slider.press('ArrowLeft');
  await expect(slider).toHaveAttribute('aria-valuetext', '20 minutes');
  await setup.next();
  await expect(household.row('Getting about Two or more cars · up to 20 min')).toBeVisible();
  expect(changes).toEqual([
    ['cars', ['Two or more']],
    ['travel', ['20']],
  ]);
});

test('keeps a saved point after clearing a reloaded draft and allows a move', async ({
  page,
  household,
  setup,
}) => {
  const state = saved();
  const location = state.steps.find((step) => step.key === 'location')!;
  const ottawaPoint = location.values;
  const changes = await editHousehold(page, state, () => {
    if (location.values?.[0] === 'M5V 3L9') {
      state.placeName = 'Toronto';
      location.values = ['43.65', '-79.38', 'America/Toronto'];
    }
  });
  await household.row(ottawa[4]).press('Enter');
  const city = setup.place;
  await expect(city).toHaveAttribute('placeholder', 'Saved location');
  await expect(city).toHaveAttribute('autocomplete', 'postal-code');
  await expect(city).toHaveValue('');
  await expect(setup.continue).toBeEnabled();
  expect(await setup.accessibilityIssues()).toEqual([]);
  await city.fill('Toronto');
  await page.reload();
  await expect(city).toHaveValue('Toronto');
  await city.clear();
  await setup.next();
  await household.row(ottawa[4]).click();
  await setup.enter('M5V 3L9');
  await expect(household.row('Where you live Toronto')).toBeVisible();
  await page.reload();
  await household.row('Where you live Toronto').click();
  await expect(city).toHaveValue('');
  await expect(city).toHaveAttribute('placeholder', 'Saved location');
  expect(changes).toEqual([
    ['location', ottawaPoint],
    ['location', ['M5V 3L9']],
  ]);
});

test('saves, abandons and removes a preference by keyboard, including after reload', async ({
  household,
  setup,
  page,
}) => {
  const changes = await editHousehold(page);
  const question = setup.question('Does your family follow a faith?');
  await household.row('Faith Catholic').press('Enter');
  await expect(question).toBeFocused();
  await expect(setup.option('Catholic')).toHaveAttribute('aria-pressed', 'true');
  await setup.option('Catholic').press('Space');
  await expect(setup.continue).toBeDisabled();
  await setup.option('Jewish').press('Space');
  await expect(setup.option('Catholic')).toHaveAttribute('aria-pressed', 'false');
  await expect(setup.option('Jewish')).toHaveAttribute('aria-pressed', 'true');
  expect(await setup.accessibilityIssues()).toEqual([]);
  await setup.continue.press('Enter');
  await expect(household.headline).toBeFocused();
  await expect(household.row('Faith Jewish')).toBeVisible();
  await page.reload();
  await household.row('Faith Jewish').press('Enter');
  await setup.option('Christian').press('Space');
  await setup.back.press('Enter');
  await expect(household.headline).toBeFocused();
  await page.reload();
  await household.row('Faith Jewish').press('Enter');
  await expect(setup.option('Jewish')).toHaveAttribute('aria-pressed', 'true');
  await setup.skip.press('Enter');
  await expect(household.row('Faith Not shared')).toBeVisible();
  await page.reload();
  await household.row('Faith Not shared').press('Enter');
  await expect(setup.continue).toBeDisabled();
  await expect(setup.pressed).toHaveCount(0);
  expect(changes).toEqual([
    ['faith', ['Jewish']],
    ['faith', []],
  ]);
});

test('abandons the edit with browser Back but restores it on a reload of the same question', async ({
  household,
  setup,
  page,
}) => {
  const changes = await editHousehold(page);
  await household.row('Faith Catholic').click();
  await setup.toggle('Hindu');
  await page.reload();
  await expect(setup.option('Hindu')).toHaveAttribute('aria-pressed', 'true');
  await page.goBack();
  await household.row('Faith Catholic').click();
  await expect(setup.option('Catholic')).toHaveAttribute('aria-pressed', 'true');
  expect(changes).toEqual([]);
});

test('collects new child details in order, gates picks and resumes back to Household', async ({
  household,
  setup,
  today,
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 680 });
  const state = saved(true);
  const child = saved().steps.filter((step) => step.key.startsWith('child1-'));
  const later = state.steps.slice(2);
  const changes = await editHousehold(page, state, () => {
    const next = child.shift();
    state.next = next?.key ?? null;
    state.returnToHousehold = !!next;
    if (next?.kind === 'name') state.steps = state.steps.slice(0, 2);
    if (next) state.steps.push({ ...next, values: null });
    else state.steps.push(...later);
  });
  await household.row(toronto[0]).click();
  await setup.related("Who's at home? Just me").click();
  await expect(setup.question("Who's at home?")).toBeFocused();
  await expect(setup.radios).toHaveCount(4);
  // A single edit stays in the app shell, without setup's progress (L2-065 criterion 4).
  await expect(setup.back).toBeVisible();
  await expect(setup.progress).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'Household' })).toHaveAttribute(
    'aria-current',
    'page',
  );
  expect(await setup.accessibilityIssues()).toEqual([]);
  const solo = setup.radio('Just me');
  await expect(solo).toBeChecked();
  await solo.press('ArrowDown');
  await page.keyboard.press('ArrowDown');
  await expect(setup.radio('Me and my kids')).toBeChecked();
  await setup.next();
  await expect(setup.question('What’s your child’s first name?')).toBeFocused();
  await setup.enter('Leo');
  await expect(setup.question('How old is Leo?')).toBeFocused();
  await today.open();
  await expect(page).toHaveURL('/setup/child1-age');
  await expect(today.nav.root).toHaveCount(0);
  await setup.enter('8');
  await expect(setup.question('What does Leo love?')).toBeFocused();
  await setup.choose('Swimming');
  await expect(setup.question('Add another child?')).toBeFocused();
  await setup.chooseRadio('No');
  await expect(household.headline).toBeFocused();
  await expect(household.row('Children Leo, 8')).toBeVisible();
  await expect(household.row('Where you live Toronto')).toBeVisible();
  expect(changes).toEqual([
    ['home', ['Me and my kids']],
    ['child1-name', ['Leo']],
    ['child1-age', ['8']],
    ['child1-interests', ['Swimming']],
    ['child1-more', ['No']],
  ]);
});
