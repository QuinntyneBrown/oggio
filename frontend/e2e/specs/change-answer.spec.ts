// Acceptance Test
// Traces to: L2-005, L2-064, L2-065, L2-066, L2-085, L2-086, L2-229, L2-230
// Description: Review each saved group, keep changes private and route older links to the saved destination.
import { expect, test } from '../fixtures/app';
import { editHousehold, household as saved } from '../fixtures/household';
import { expectMock, visualOptions } from '../fixtures/visual';

test.use(visualOptions);

const ottawa = [
  'You Maya',
  'Partner Luca, 38 · Live music, Cooking, Cycling',
  'Children Leo, 8 · Ada, 5',
  'Where you live Ottawa',
  'Getting about One car · up to 25 min',
  'Faith Catholic',
];
const toronto = [
  'You Anastasia-Marguerite',
  'Where you live Toronto',
  'Getting about No car · up to 20 min',
  'Faith Not shared',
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
    await expect(page.getByRole('link', { name: /^Personalisation/ })).toBeFocused();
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
  await travel.press('Enter');
  await expect(household.edit.distance).toHaveValue('60');
  await expect(household.edit.distance).toHaveAttribute('aria-valuetext', '120 minutes');
  await expect(household.edit.distance).toHaveAccessibleDescription(
    /Your saved limit stays until you move the slider/,
  );
  await household.edit.distance.press('ArrowLeft');
  await expect(household.edit.distance).toHaveAttribute('aria-valuetext', '55 minutes');
  await household.edit.up.click();
  await expect(travel).toBeVisible();
  await setup.open('travel');
  await expect(page).toHaveURL('/today');
});

const savedRows = [
  ['about', 'You', ottawa[0]],
  ['partner', 'Partner', ottawa[1]],
  ['children', 'Children', ottawa[2]],
  ['location', 'Where you live', ottawa[3]],
  ['driving', 'Getting about', ottawa[4]],
  ['faith', 'Faith', ottawa[5]],
] as const;

for (const [group, label, row] of savedRows) {
  test(
    'reopens the saved ' + label + ' group with no setup questions or exposed coordinates',
    async ({ household, page }) => {
      const changes = await editHousehold(page);
      await household.row(row).press('Enter');
      const edit = household.edit;
      await expect(page).toHaveURL('/household/edit/' + group);
      await expect(edit.title).toHaveAccessibleName(label);
      await expect(edit.others.getByRole('link')).toHaveCount(5);
      await expect(edit.others).not.toContainText(/45\.42|-75\.7|America\/Toronto/);
      if (group === 'about') {
        await expect(edit.yourName).toHaveValue('Maya');
        await edit.yourName.fill('Ava');
        await edit.radio('Just me').check();
        await expect(edit.main).toContainText('your partner and children');
      } else if (group === 'partner') {
        await expect(edit.age).toHaveValue('38');
        await edit.age.fill('39');
      } else if (group === 'children') {
        await edit.child('Leo').click();
        await expect(edit.name).toHaveValue('Leo');
        await edit.name.fill('Ben');
      } else if (group === 'location') {
        await expect(edit.city).toHaveAttribute('placeholder', 'Saved location');
        await expect(edit.city).toHaveValue('');
        await edit.city.fill('Toronto');
      } else if (group === 'driving') {
        await expect(edit.distance).toHaveValue('25');
        await edit.radio('None').check();
        await edit.distance.press('ArrowRight');
      } else {
        await expect(edit.radio('Catholic')).toBeChecked();
        await edit.radio('Catholic').press('Space');
        await expect(edit.radio('Catholic')).not.toBeChecked();
      }
      await expect(edit.save).toBeEnabled();
      await page.goBack();
      await expect(household.row(row)).toBeVisible();
      expect(changes).toEqual([]);
      await page.reload();
      await expect(household.row(row)).toBeVisible();
    },
  );
}

for (const key of ['name', 'home', 'partner-name', 'child1-name', 'child2-age', 'cars', 'travel']) {
  test(
    'a bookmarked ' + key + ' edit cannot reopen a retired form',
    async ({ setup, page, today }) => {
      const changes = await editHousehold(page);
      await setup.edit(key);
      await expect(page).toHaveURL(today.path);
      await expect(setup.current).toHaveCount(0);
      expect(changes).toEqual([]);
    },
  );
}

for (const key of ['about', 'partner', 'children', 'faith', 'location', 'driving']) {
  test(
    'a saved ' + key + ' edit link keeps Household selected and its actions in view',
    async ({ household, setup, page }) => {
      await page.setViewportSize({ width: 320, height: 640 });
      const changes = await editHousehold(page);
      await setup.edit(key);
      await expect(page).toHaveURL('/household/edit/' + key);
      await expect(household.nav.tab('Household')).toHaveAttribute('aria-current', 'page');
      await expect(household.edit.save).toBeInViewport({ ratio: 1 });
      const save = (await household.edit.save.boundingBox())!;
      expect(save.y + save.height).toBeLessThanOrEqual((await household.tabBar()).top);
      await household.edit.up.press('Enter');
      await expect(page).toHaveURL('/household');
      expect(changes).toEqual([]);
    },
  );
}
