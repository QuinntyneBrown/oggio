// Acceptance Test
// Traces to: L2-007, L2-012, L2-013, L2-014, L2-015, L2-016, L2-018, L2-020, L2-021, L2-022, L2-023, L2-064, L2-065, L2-229, L2-230
// Description: Review the saved household and change one group of answers at a time.
import { hold } from '../fixtures/announcements';
import { answerLocation } from '../fixtures/geolocation';
import { editGroups, household as family } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { interests } from '../fixtures/setup';

const sections = [
  ['about', 'You', 'You Maya'],
  ['partner', 'Partner', 'Partner Luca, 38 · Live music, Cooking, Cycling'],
  ['children', 'Children', 'Children Leo, 8 · Ada, 5'],
  ['location', 'Where you live', 'Where you live Ottawa'],
  ['driving', 'Getting about', 'Getting about One car · up to 25 min'],
  ['faith', 'Faith', 'Faith Catholic'],
] as const;

function updated(answers: Record<string, string[]>) {
  const state = family();
  for (const step of state.steps) if (answers[step.key]) step.values = answers[step.key];
  return state;
}

test('groups saved answers under People, Place & travel and Faith in that order', async ({
  page,
  household,
}) => {
  await editGroups(page);
  await expect(household.headline).toBeVisible();
  await expect(household.intro).toBeVisible();
  const groups = ['People', 'Place & travel', 'Faith'];
  await expect(household.answers.getByRole('heading', { level: 2 })).toHaveText(groups);
  for (const [index, name] of groups.entries()) {
    const links = household.answers.getByRole('list', { name, exact: true }).getByRole('link');
    await expect(links).toHaveCount([3, 2, 1][index]);
  }
  await expect(household.rows).toHaveCount(sections.length);
  for (const [index, [key, , label]] of sections.entries()) {
    const row = household.rows.nth(index);
    await expect(row).toHaveAccessibleName(label);
    await expect(row).toHaveAttribute('href', '/household/edit/' + key);
    await expect(row.locator('og-icon')).toBeVisible();
  }
  const you = household.row('You Maya');
  for (const width of [575, 576, 991, 992]) {
    await page.setViewportSize({ width, height: 844 });
    const label = (await you.getByText('You', { exact: true }).boundingBox())!;
    const value = (await you.getByText('Maya', { exact: true }).boundingBox())!;
    if (width < 576) expect(value.y).toBeGreaterThan(label.y);
    else {
      expect(label.width).toBe(144);
      expect(value.x).toBeGreaterThanOrEqual(label.x + label.width);
    }
    const list = (await household.answers.boundingBox())!;
    for (const side of [page.getByRole('region', { name: 'Appearance' }), household.yourData]) {
      const part = (await side.boundingBox())!;
      if (width < 992) expect(part.y).toBeGreaterThanOrEqual(list.y + list.height);
      else expect(part.x).toBeGreaterThan(list.x + list.width);
    }
  }
});

for (const [key, heading, row] of sections) {
  test(
    'opens ' + heading + ' in the finished app and lists only the other answers',
    async ({ page, household }) => {
      const writes = await editGroups(page);
      const edit = household.edit;
      await household.row(row).press('Enter');
      await expect(page).toHaveURL('/household/edit/' + key);
      await expect(edit.title).toHaveAccessibleName(heading);
      await expect(edit.title).toBeFocused();
      await expect(household.nav.tab('Household')).toHaveAttribute('aria-current', 'page');
      await expect(page.getByRole('progressbar')).toHaveCount(0);
      await expect(page.locator('.onboard__aside')).toHaveCount(0);
      await expect(edit.others.getByRole('link')).toHaveCount(5);
      for (const [other, , name] of sections) {
        await expect(edit.others.getByRole('link', { name, exact: true })).toHaveCount(
          other === key ? 0 : 1,
        );
      }
      await expect(edit.others).toContainText(
        'Changes apply from tomorrow’s picks. Today’s stay as they are.',
      );
      await expect(edit.others).not.toContainText('45.42');
      await expect(edit.save).toBeEnabled();
      await edit.up.press('Enter');
      await expect(household.headline).toBeFocused();
      expect(writes).toEqual([]);
    },
  );
}

for (const width of [320, 767, 768, 991, 992, 1280]) {
  test('keeps the edit controls reachable at ' + width + 'px', async ({ page, household }) => {
    await page.setViewportSize({ width, height: 640 });
    await editGroups(page);
    const edit = household.edit;
    await household.row(sections[1][2]).click();
    await expect(edit.title).toBeVisible();
    await expect(edit.up).toBeVisible();
    for (const action of [edit.cancel, edit.save])
      await expect(action).toBeInViewport({ ratio: 1 });
    const title = (await edit.title.boundingBox())!;
    const form = (await edit.name.boundingBox())!;
    const others = (await edit.others.boundingBox())!;
    const save = (await edit.save.boundingBox())!;
    expect((await edit.cancel.boundingBox())!.x).toBeLessThan(save.x);
    if (width < 768) {
      await expect(edit.back).toBeHidden();
      expect((await edit.up.boundingBox())!.y).toBeLessThan(title.y);
      expect(save.y + save.height).toBeLessThanOrEqual((await household.tabBar()).top);
    } else {
      await expect(edit.title).toHaveAccessibleName('Your household – Partner');
      expect((await edit.back.boundingBox())!.x).toBeLessThan(title.x);
    }
    if (width < 992) expect(others.y).toBeGreaterThan(form.y + form.height);
    else expect(others.x).toBeGreaterThan(form.x + form.width);
    await household.scrollToEnd();
    await expect(edit.save).toBeInViewport({ ratio: 1 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    expect(await edit.accessibilityIssues()).toEqual([]);
  });
}

test('updates a name with its home choice and announces the saved answer once', async ({
  page,
  household,
}) => {
  const writes = await editGroups(page, family(), updated({ name: ['Nora'] }));
  const edit = household.edit;
  await household.row('You Maya').click();
  await expect(edit.yourName).toHaveValue('Maya');
  await expect(edit.radio('Me, a partner and kids')).toBeChecked();
  await edit.yourName.fill('  ');
  await edit.yourName.blur();
  await expect(edit.save).toBeDisabled();
  await expect(edit.alert).toContainText('Add your first name so we know what to call you.');
  await edit.yourName.fill('Nora');
  await edit.save.press('Enter');
  await expect(page).toHaveURL('/household');
  await expect(household.headline).toBeFocused();
  await expect(household.row('You Nora')).toBeVisible();
  await expect(household.saved).toHaveClass(/toast--success/);
  await household.ok.press('Enter');
  await expect(household.saved).toHaveCount(0);
  await page.reload();
  await expect(household.row('You Nora')).toBeVisible();
  await expect(household.saved).toHaveCount(0);
  expect(writes).toEqual([['about', { name: 'Nora', home: 'family' }]]);
});

test('leaves a changed group without saving or asking for confirmation', async ({
  page,
  household,
}) => {
  await page.setViewportSize({ width: 1024, height: 768 });
  const writes = await editGroups(page);
  const edit = household.edit;
  const dialogs: string[] = [];
  page.on('dialog', async (dialog) => {
    dialogs.push(dialog.message());
    await dialog.dismiss();
  });
  for (const exit of [edit.cancel, edit.back, edit.up, null]) {
    await household.row('You Maya').click();
    await expect(edit.yourName).toHaveValue('Maya');
    await edit.yourName.fill('Unsaved');
    if (exit) await exit.click();
    else await page.goBack();
    await expect(household.row('You Maya')).toBeVisible();
    await expect(household.saved).toHaveCount(0);
  }
  expect(dialogs).toEqual([]);
  expect(writes).toEqual([]);
});

test('switching to another group discards edits and omits absent people', async ({
  page,
  household,
}) => {
  const writes = await editGroups(page, family(true));
  const edit = household.edit;
  await expect(household.rows).toHaveCount(4);
  await household.row('You Anastasia-Marguerite').click();
  await expect(edit.others.getByRole('link')).toHaveCount(3);
  await expect(edit.others).not.toContainText(/Partner|Children/);
  await edit.yourName.fill('Unsaved');
  await edit.link('Faith Not shared').click();
  await expect(page).toHaveURL('/household/edit/faith');
  await edit.link('You Anastasia-Marguerite').click();
  await expect(edit.yourName).toHaveValue('Anastasia-Marguerite');
  expect(writes).toEqual([]);
});

test('saves partner name, age and optional interests in one write', async ({ page, household }) => {
  const writes = await editGroups(
    page,
    family(),
    updated({ 'partner-name': ['Sam'], 'partner-age': ['39'], 'partner-interests': [] }),
  );
  const edit = household.edit;
  await household.row(sections[1][2]).click();
  await expect(edit.name).toHaveValue('Luca');
  await expect(edit.age).toHaveValue('38');
  for (const chip of interests) await expect(edit.button(chip)).toBeVisible();
  for (const chip of ['Live music', 'Cooking', 'Cycling']) {
    await expect(edit.button(chip)).toHaveAttribute('aria-pressed', 'true');
    await edit.button(chip).click();
  }
  await expect(edit.count('Pick any')).toBeVisible();
  await edit.name.fill('Sam');
  await edit.age.fill('17');
  await edit.age.blur();
  await expect(edit.save).toBeDisabled();
  await expect(edit.alert).toContainText('Enter an age from 18 to 120.');
  await edit.age.fill('38');
  await edit.button('One year older').click();
  await expect(edit.age).toHaveValue('39');
  await edit.save.click();
  await expect(household.row('Partner Sam, 39')).toBeVisible();
  expect(writes).toEqual([['partner', { name: 'Sam', age: 39, interests: [] }]]);
});

test('clears Faith with the keyboard without a skip button', async ({ page, household }) => {
  const writes = await editGroups(page, family(), updated({ faith: [] }));
  const edit = household.edit;
  await household.row('Faith Catholic').press('Enter');
  await expect(edit.button('Skip this question')).toHaveCount(0);
  const catholic = edit.radio('Catholic');
  await expect(catholic).toBeChecked();
  await catholic.press('Space');
  await expect(catholic).not.toBeChecked();
  await expect(edit.save).toBeEnabled();
  await edit.save.press('Enter');
  await expect(household.row('Faith Not shared')).toBeVisible();
  await page.reload();
  await household.row('Faith Not shared').click();
  await expect(catholic).not.toBeChecked();
  expect(writes).toEqual([['faith', { faith: null }]]);
});

test('changes the car count and travel limit together', async ({ page, household }) => {
  const writes = await editGroups(
    page,
    family(),
    updated({ cars: ['Two or more'], travel: ['20'] }),
  );
  const edit = household.edit;
  await household.row(sections[4][2]).click();
  await expect(edit.radio('One')).toBeChecked();
  await expect(edit.distance).toHaveValue('25');
  await edit.radio('Two or more').check();
  await edit.distance.press('ArrowLeft');
  await expect(edit.distance).toHaveAttribute('aria-valuetext', '20 minutes');
  await edit.save.click();
  await expect(household.row('Getting about Two or more cars · up to 20 min')).toBeVisible();
  expect(writes).toEqual([['driving', { cars: 2, minutes: 20 }]]);
});

test('keeps a saved location private and accepts a new city or device point', async ({
  page,
  household,
}) => {
  const toronto = updated({ location: ['43.65', '-79.38', 'America/Toronto'] });
  toronto.placeName = 'Toronto';
  await answerLocation(page, 'denied');
  await page.route('**/api/location', (route) => route.fulfill({ json: { placeName: 'Ottawa' } }));
  const writes = await editGroups(page, family(), family(), toronto, family());
  const edit = household.edit;
  await household.row('Where you live Ottawa').click();
  await expect(edit.city).toHaveAttribute('placeholder', 'Saved location');
  await expect(edit.city).toHaveValue('');
  await expect(edit.main).not.toContainText('45.42');
  await expect(edit.save).toBeEnabled();
  await edit.save.click();
  await household.row('Where you live Ottawa').click();
  await edit.city.fill('Toronto');
  await edit.save.click();
  await household.row('Where you live Toronto').click();
  await edit.button('Use my location').click();
  await expect(edit.alert).toBeVisible();
  await answerLocation(page, 'found');
  await edit.button('Use my location').click();
  await expect(edit.text('Found you near Ottawa')).toBeVisible();
  await edit.save.click();
  await expect(household.row('Where you live Ottawa')).toBeVisible();
  const zone = await page.evaluate(() => Intl.DateTimeFormat().resolvedOptions().timeZone);
  expect(writes).toEqual([
    ['location', {}],
    ['location', { place: 'Toronto' }],
    ['location', { point: ['45.42', '-75.70', zone] }],
  ]);
});

test('typing a city ends the wait for the device', async ({ page, household }) => {
  await answerLocation(page, 'found');
  await page.route('**/api/location', (route) => route.fulfill({ json: { placeName: 'Ottawa' } }));
  const writes = await editGroups(page, family(), family());
  const edit = household.edit;
  await household.row('Where you live Ottawa').click();
  const release = await hold(page, '**/api/location', 'POST');
  const asked = page.waitForRequest('**/api/location');
  await edit.button('Use my location').click();
  await asked;
  await expect(edit.save).toBeDisabled();
  await edit.city.fill('Toronto');
  await expect(edit.button('Use my location')).toBeEnabled();
  const answered = page.waitForResponse('**/api/location');
  release();
  await answered;
  await edit.save.click();
  await expect(household.row('Where you live Ottawa')).toBeVisible();
  expect(writes).toEqual([['location', { place: 'Toronto' }]]);
});

const leo = { name: 'Leo', age: 8, interests: ['Swimming'] };
const ada = { name: 'Ada', age: 5, interests: ['Science'] };

test('the name shortcuts open the right child and focus the requested answer', async ({
  page,
  household,
}) => {
  const writes = await editGroups(page);
  const edit = household.edit;
  for (const [label, focus, control] of [
    ['Age 8', 'age-1', edit.age],
    ['Interests Swimming', 'interests-1', edit.button('Animals')],
  ] as const) {
    await page.goto('/household/edit/children/1/name');
    await edit.name.fill('Unsaved');
    await edit.link(label).press('Enter');
    await expect(page).toHaveURL('/household/edit/children?focus=' + focus);
    await expect(edit.child('Leo')).toHaveAttribute('aria-expanded', 'true');
    await expect(control).toBeFocused();
    await expect(edit.name).toHaveValue('Leo');
    await expect(edit.age).toHaveValue('8');
    await expect(edit.button('Swimming')).toHaveAttribute('aria-pressed', 'true');
  }
  expect(writes).toEqual([]);
});

test('opens a child name from its card and preserves siblings, ages and interests', async ({
  page,
  household,
}) => {
  const writes = await editGroups(page, family(), updated({ 'child1-name': ['Noah'] }));
  const edit = household.edit;
  await household.row(sections[2][2]).click();
  await edit.child('Leo').click();
  await edit.link('Edit Leo’s name').click();
  await expect(page).toHaveURL('/household/edit/children/1/name');
  await page.reload();
  await expect(edit.title).toHaveAccessibleName('Leo’s name');
  await expect(
    edit.text('What we call Leo in picks and reminders. Nothing else about Leo changes.'),
  ).toBeVisible();
  await expect(edit.name).toHaveValue('Leo');
  await expect(edit.main.getByRole('textbox')).toHaveCount(1);
  const other = page.getByRole('navigation', { name: 'Leo’s other answers' });
  const links = other.getByRole('link');
  await expect(links).toHaveCount(4);
  for (const [index, name] of [
    'Age 8',
    'Interests Swimming',
    'Other children Ada, 5',
    'Who’s at home Me, a partner and kids',
  ].entries()) {
    await expect(links.nth(index)).toHaveAccessibleName(name);
  }
  const save = edit.button('Save');
  await edit.name.clear();
  await edit.name.blur();
  await expect(edit.alert).toHaveText('Add a name so we know what to call them.');
  await expect(save).toBeDisabled();
  await edit.name.fill('Noah');
  await save.click();
  await expect(household.row('Children Noah, 8 · Ada, 5')).toBeVisible();
  expect(writes).toEqual([['children', { children: [{ ...leo, name: 'Noah' }, ada] }]]);
});

test('edits the second child by keyboard and keeps the first child unchanged after reload', async ({
  page,
  household,
}) => {
  const state = updated({
    'child2-name': ['Rae'],
    'child2-age': ['17'],
    'child2-interests': ['Painting'],
  });
  const writes = await editGroups(page, family(), state);
  const edit = household.edit;
  await household.row(sections[2][2]).press('Enter');
  await expect(edit.child('Ada')).toHaveAttribute('aria-expanded', 'true');
  await edit.name.fill('Rae');
  await edit.age.fill('16');
  const older = edit.button('One year older');
  await older.press('Enter');
  await expect(edit.age).toHaveValue('17');
  await expect(older).toBeDisabled();
  await edit.button('Science').press('Space');
  await edit.button('Painting').press('Enter');
  await edit.save.press('Enter');
  await expect(household.row('Children Leo, 8 · Rae, 17')).toBeVisible();
  await page.reload();
  await household.row('Children Leo, 8 · Rae, 17').press('Enter');
  await expect(edit.button('Painting')).toHaveAttribute('aria-pressed', 'true');
  await edit.link('Edit Rae’s name').press('Enter');
  await expect(page).toHaveURL('/household/edit/children/2/name');
  await expect(edit.name).toHaveValue('Rae');
  await expect(edit.link('Other children Leo, 8')).toBeVisible();
  expect(writes).toEqual([
    ['children', { children: [leo, { name: 'Rae', age: 17, interests: ['Painting'] }] }],
  ]);
});

test('adding a child focuses their name and stops at ten without persisting unfinished changes', async ({
  page,
  household,
}) => {
  await page.setViewportSize({ width: 1280, height: 800 });
  const writes = await editGroups(page);
  const edit = household.edit;
  await household.row(sections[2][2]).click();
  const add = edit.button('Add another child');
  for (const name of ['Amy', 'Ben', 'Cal', 'Dan', 'Eva', 'Freya', 'Gus', 'Hal']) {
    await add.press('Enter');
    await expect(edit.name).toBeFocused();
    await expect(edit.name).toHaveValue('');
    await expect(edit.save).toBeDisabled();
    await edit.name.fill(name);
  }
  await expect(edit.age).toHaveAttribute('placeholder', '–');
  await expect(edit.button('One year younger')).toBeDisabled();
  await expect(add).toBeDisabled();
  await expect(edit.text('You can add up to 10 children.')).toBeVisible();
  await edit.button('Remove Hal').click();
  await expect(edit.name).toHaveValue('Leo');
  await expect(add).toBeEnabled();
  await edit.cancel.click();
  await expect(household.row(sections[2][2])).toBeVisible();
  expect(writes).toEqual([]);
});

test('adds a child, corrects an age and removes a sibling in the same form', async ({
  page,
  household,
}) => {
  const state = updated({
    'child2-name': ['Emil'],
    'child2-age': ['3'],
    'child2-interests': ['Animals'],
  });
  const writes = await editGroups(page, family(), state);
  const edit = household.edit;
  await household.row(sections[2][2]).click();
  await expect(edit.name).toHaveValue('Ada');
  await expect(edit.button('Science')).toHaveAttribute('aria-pressed', 'true');
  await edit.button('Add another child').click();
  await expect(edit.save).toBeDisabled();
  await edit.name.fill('Emil');
  await edit.age.fill('18');
  await edit.age.blur();
  await expect(edit.alert).toContainText('Enter an age from 0 to 17.');
  await expect(edit.save).toBeDisabled();
  await edit.age.fill('3');
  await edit.button('Animals').click();
  await edit.child('Ada').click();
  await edit.button('Remove Ada').click();
  await expect(edit.child('Ada')).toHaveCount(0);
  await expect(edit.name).toHaveValue('Leo');
  await edit.save.click();
  await expect(household.row('Children Leo, 8 · Emil, 3')).toBeVisible();
  expect(writes).toEqual([
    [
      'children',
      {
        children: [
          { ...leo, previousIndex: 1 },
          { name: 'Emil', age: 3, interests: ['Animals'], previousIndex: 0 },
        ],
      },
    ],
  ]);
});

test('expands a sibling with an API field error and retries without losing other changes', async ({
  page,
  household,
}) => {
  const state = updated({ 'child1-age': ['9'], 'child2-name': ['Ann'] });
  const writes = await editGroups(page, family(), state);
  const edit = household.edit;
  const message = 'Enter just a first name.';
  await page.route(
    '**/api/steps/children?returnToHousehold=true',
    (route) =>
      route.fulfill({
        status: 400,
        json: {
          detail: 'Some answers need another look.',
          errors: { 'children[1].name': [message] },
        },
      }),
    { times: 1 },
  );
  await household.row(sections[2][2]).click();
  await edit.child('Leo').click();
  await edit.button('One year older').click();
  await edit.save.click();
  await expect(edit.name).toHaveValue('Ada');
  await expect(edit.main).toContainText(message);
  await expect(edit.name).toHaveAttribute('aria-invalid', 'true');
  await edit.name.fill('Ann');
  await edit.save.click();
  await expect(household.row('Children Leo, 9 · Ann, 5')).toBeVisible();
  expect(writes).toEqual([
    [
      'children',
      {
        children: [
          { ...leo, age: 9 },
          { ...ada, name: 'Ann' },
        ],
      },
    ],
  ]);
});

test('finishes newly required groups in order and resumes the missing group after reload', async ({
  page,
  household,
}) => {
  const pending = (next: 'partner' | 'children') => {
    const state = family();
    state.next = next;
    state.returnToHousehold = true;
    state.steps = state.steps.filter(
      (step) =>
        !step.key.startsWith('child') && (next !== 'partner' || !step.key.startsWith('partner-')),
    );
    return state;
  };
  const finished = updated({ 'child1-more': ['No'] });
  finished.steps = finished.steps.filter((step) => !step.key.startsWith('child2-'));
  const writes = await editGroups(
    page,
    family(true),
    pending('partner'),
    pending('children'),
    finished,
  );
  const edit = household.edit;
  await household.row('You Anastasia-Marguerite').click();
  await edit.yourName.fill('Maya');
  await edit.radio('Me, a partner and kids').check();
  await edit.save.click();
  await expect(page).toHaveURL('/household/edit/partner');
  await expect(edit.save).toBeDisabled();
  await edit.name.fill('Luca');
  await edit.age.fill('38');
  for (const chip of ['Live music', 'Cooking', 'Cycling']) await edit.button(chip).click();
  await edit.save.click();
  await expect(page).toHaveURL('/household/edit/children');
  await page.reload();
  await expect(edit.title).toHaveAccessibleName('Children');
  await expect(household.saved).toHaveCount(0);
  await edit.name.fill('Leo');
  await edit.age.fill('8');
  await edit.button('Swimming').click();
  await edit.save.click();
  await expect(household.row('Children Leo, 8')).toBeVisible();
  await expect(household.saved).toBeVisible();
  expect(writes).toEqual([
    ['about', { name: 'Maya', home: 'family' }],
    ['partner', { name: 'Luca', age: 38, interests: ['Live music', 'Cooking', 'Cycling'] }],
    ['children', { children: [leo] }],
  ]);
  await household.ok.click();
  await page.goto('/household/edit/children/1/name');
  await expect(edit.link('Add another child')).toBeVisible();
  await expect(edit.link('Other children')).toHaveCount(0);
  await edit.link('Add another child').press('Enter');
  await expect(page).toHaveURL('/household/edit/children?focus=add');
  await expect(edit.name).toBeFocused();
  await expect(edit.name).toHaveValue('');
  await expect(edit.save).toBeDisabled();
  await expect(edit.child('Leo')).toHaveAttribute('aria-expanded', 'false');
  expect(writes).toHaveLength(3);
});

test('warns about removed people and only removes them on save', async ({ page, household }) => {
  const solo = family(true);
  solo.steps.find((step) => step.key === 'name')!.values = ['Maya'];
  const writes = await editGroups(page, family(), solo);
  const edit = household.edit;
  await household.row('You Maya').click();
  await edit.radio('Just me').check();
  await expect(edit.main).toContainText('your partner and children');
  await edit.up.click();
  await expect(household.row(sections[1][2])).toBeVisible();
  await household.row('You Maya').click();
  await edit.radio('Just me').check();
  await edit.save.click();
  await expect(household.rows).toHaveCount(4);
  await page.reload();
  await expect(household.answers).not.toContainText(/Partner|Children|Luca|Leo|Ada/);
  expect(writes).toEqual([['about', { name: 'Maya', home: 'solo' }]]);
});

test('a failed write keeps the edited answer available for retry', async ({ page, household }) => {
  const writes = await editGroups(page, family(), updated({ faith: ['Jewish'] }));
  await page.route(
    '**/api/steps/faith?returnToHousehold=true',
    (route) => route.fulfill({ status: 503, json: {} }),
    { times: 1 },
  );
  const edit = household.edit;
  await household.row('Faith Catholic').click();
  await edit.radio('Jewish').click();
  await edit.save.click();
  await expect(edit.alert).toBeFocused();
  for (const words of ['Couldn’t save. Please try again.', 'Your answer is still here.'])
    await expect(edit.alert).toContainText(words);
  await expect(edit.radio('Jewish')).toBeChecked();
  await edit.save.click();
  await expect(household.row('Faith Jewish')).toBeVisible();
  expect(writes).toEqual([['faith', { faith: 'Jewish' }]]);
});

test('missing members and unknown child numbers cannot be opened through a saved link', async ({
  page,
  household,
}) => {
  const writes = await editGroups(page, family(true));
  for (const route of [
    'partner',
    'children',
    'children/0/name',
    'children/1/name',
    'children/11/name',
  ]) {
    await page.goto('/household/edit/' + route);
    await expect(page).toHaveURL('/household');
    await expect(household.headline).toBeVisible();
  }
  expect(writes).toEqual([]);
});
