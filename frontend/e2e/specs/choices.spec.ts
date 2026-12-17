// Acceptance Test
// Traces to: L2-015, L2-017, L2-088, L2-235
// Description: Check named choices, restored interests and the native weekday menu.
import { expect, test } from '../fixtures/app';
import { editHousehold, household, resumeSetup } from '../fixtures/household';

test('each one-answer question is a named radio group worked with the arrow keys', async ({
  setup,
  page,
}) => {
  for (const [key, name, first, second] of [
    ['about', "Who's at home?", 'Just me', 'Me and a partner'],
    ['faith', 'Does your family follow a faith?', 'Christian', 'Catholic'],
    ['driving', 'Cars in the household', 'None', 'One'],
  ] as const) {
    await test.step(key, async () => {
      await page.unroute('**/api/household');
      await resumeSetup(page, key);
      await expect(setup.radio(first)).toBeVisible();
      const question = name;
      await expect(setup.choices(question)).toBeVisible();
      await expect(setup.pressed).toHaveCount(0);
      await setup.radio(first).press('Space');
      await expect(setup.radio(first)).toBeChecked();
      await setup.key('ArrowRight');
      await expect(setup.radio(second)).toBeChecked();
      await expect(setup.radio(second)).toBeFocused();
      await expect(setup.radio(first)).not.toBeChecked();
      // The whole group is one Tab stop, so Tab leaves it from the chosen answer.
      await setup.tab();
      for (const radio of await setup.radios.all()) await expect(radio).not.toBeFocused();
      expect(await setup.accessibilityIssues()).toEqual([]);
      await page.reload();
      await expect(setup.radio(second)).toBeChecked();
    });
  }
});

for (const [key, saved] of [
  ['about', 'Me, a partner and kids'],
  ['faith', 'Catholic'],
  ['driving', 'One'],
] as const)
  test(`the last of two quick keys is the answer on a busy page: ${key}`, async ({
    setup,
    page,
  }) => {
    await resumeSetup(page, key);
    const answer = setup.radio(saved);
    await answer.check();
    await answer.focus();
    await setup.rendered();
    // Both keys wait until the page is free again, so it is not drawn between them.
    const busy = page.evaluate(() => {
      const end = performance.now() + 400;
      while (performance.now() < end);
    });
    await Promise.all([busy, setup.key('ArrowLeft'), setup.key('ArrowRight')]);
    await setup.rendered();
    await expect(answer).toBeFocused();
    await expect(answer).toBeChecked();
  });

test('choosing the chosen faith again clears it by key or pointer, and Skip still works', async ({
  setup,
  page,
}) => {
  const state = household();
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  const changes: unknown[] = [];
  await page.route('**/api/steps/faith', (route) => {
    changes.push(route.request().postDataJSON());
    state.next = 'location';
    return route.fulfill({ json: { next: 'location' } });
  });
  await setup.open('faith');
  const catholic = setup.radio('Catholic');
  await expect(catholic).toBeChecked();
  await catholic.press('Space');
  await expect(catholic).not.toBeChecked();
  await expect(catholic).toBeFocused();
  await expect(setup.continue).toBeDisabled();
  await expect(setup.skip).toBeEnabled();
  await catholic.press('Space');
  await expect(catholic).toBeChecked();
  await catholic.click();
  await expect(catholic).not.toBeChecked();
  await page.reload();
  await expect(setup.skip).toBeEnabled();
  for (const radio of await setup.radios.all()) await expect(radio).not.toBeChecked();
  await setup.radio('Hindu').click();
  await expect(setup.radio('Hindu')).toBeChecked();
  await setup.skip.press('Enter');
  await setup.waitFor('location');
  expect(changes).toEqual([{ faith: null }]);
});

test('a required answer stays chosen when it is chosen again', async ({ setup, page }) => {
  await resumeSetup(page, 'about');
  const yes = setup.radio('Me and my kids');
  await yes.press('Space');
  await yes.press('Space');
  await expect(yes).toBeChecked();
  await yes.click();
  await expect(yes).toBeChecked();
});

test('all interests are available, toggle independently and restore after saving', async ({
  setup,
  page,
}) => {
  const state = household();
  const interests = state.steps.find((step) => step.key === 'partner-interests')!;
  interests.values = ['Painting'];
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  await page.route('**/api/steps/partner', (route) => {
    interests.values = route.request().postDataJSON().interests;
    state.next = 'children';
    return route.fulfill({ json: { next: state.next } });
  });
  await setup.open('partner');
  await expect(setup.interests('What Luca enjoys')).toBeVisible();
  await expect(setup.option('Painting')).toHaveAttribute('aria-pressed', 'true');
  await expect(setup.options).toHaveCount(16);
  await expect(setup.more).toHaveCount(0);
  await setup.option('Books').press('Space');
  await setup.option('Animals').press('Enter');
  await expect(setup.pressed).toHaveText(['Animals', 'Painting', 'Books']);
  await setup.option('Painting').press('Space');
  await expect(setup.option('Painting')).toHaveAttribute('aria-pressed', 'false');
  await expect(setup.option('Animals')).toHaveAttribute('aria-pressed', 'true');
  await setup.continue.press('Enter');
  await setup.waitFor('children');
  await page.reload();
  await setup.previous.click();
  await expect(setup.pressed).toHaveText(['Animals', 'Books']);
});

test('plans ask who goes with named radios and which day with a native menu', async ({
  plans,
  page,
}) => {
  await editHousehold(page);
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
  await plans.open();
  await expect(plans.add).toBeEnabled();
  await plans.add.press('Enter');
  const { group, every, days } = plans.editor;
  await expect(group).toBeVisible();
  await expect(group).toHaveAccessibleName('Who goes');
  await expect(every).toBeVisible();
  await expect(days).toHaveCount(7);
  // Native menus handle navigation keys differently on macOS. Use type-ahead.
  await every.press('m');
  await expect(every).toHaveValue('Monday');
  // Refocus to start a new search without waiting for the type-ahead timeout.
  await page.keyboard.press('Tab');
  await page.keyboard.press('Shift+Tab');
  await expect(every).toBeFocused();
  await page.keyboard.press('t');
  await expect(every).toHaveValue('Tuesday');
});
