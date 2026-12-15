// Acceptance Test
// Traces to: L2-015, L2-017, L2-088
// Description: One-answer questions are named radio groups, interests toggle one by one, and both restore.
import { expect, test } from '../fixtures/app';
import { editHousehold, household, resumeSetup } from '../fixtures/household';

test('each one-answer question is a named radio group worked with the arrow keys', async ({
  setup,
  page,
}) => {
  for (const [key, name, first, second] of [
    ['home', "Who's at home?", 'Just me', 'Me and a partner'],
    ['child1-more', null, 'Yes', 'No'],
    ['faith', 'Does your family follow a faith?', 'Christian', 'Catholic'],
    ['cars', null, 'None', 'One'],
  ] as const) {
    await test.step(key, async () => {
      await page.unroute('**/api/household');
      await resumeSetup(page, key);
      await expect(setup.radio(first)).toBeVisible();
      const question = name ?? (await setup.title.innerText());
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

test('choosing the chosen faith again clears it by key or pointer, and Skip still works', async ({
  household: screen,
  setup,
  page,
}) => {
  const changes = await editHousehold(page);
  await screen.row('Faith Catholic').press('Enter');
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
  await expect(screen.row('Faith Not shared')).toBeVisible();
  expect(changes).toEqual([['faith', []]]);
});

test('a required answer stays chosen when it is chosen again', async ({ setup, page }) => {
  await resumeSetup(page, 'child1-more');
  const yes = setup.radio('Yes');
  await yes.press('Space');
  await yes.press('Space');
  await expect(yes).toBeChecked();
  await yes.click();
  await expect(yes).toBeChecked();
});

test('interests toggle one by one, More… moves to what it adds, and answers restore', async ({
  household: screen,
  setup,
  page,
}) => {
  const state = household();
  await editHousehold(page, state);
  state.steps.find((step) => step.key === 'partner-interests')!.values = ['Painting'];
  await page.goto('/setup/partner-interests?from=household');
  await expect(setup.interests('What does Luca love?')).toBeVisible();
  await expect(setup.option('Painting')).toHaveAttribute('aria-pressed', 'true');
  await setup.more.press('Enter');
  await expect(setup.options).toHaveCount(15);
  await expect(setup.options.nth(9)).toBeFocused();
  await setup.key('Space');
  await setup.option('Animals').press('Enter');
  const chosen = ['Animals', 'Painting', await setup.options.nth(9).innerText()];
  await expect(setup.pressed).toHaveText(chosen);
  await setup.option('Painting').press('Space');
  await expect(setup.option('Painting')).toHaveAttribute('aria-pressed', 'false');
  await expect(setup.option('Animals')).toHaveAttribute('aria-pressed', 'true');
  await setup.continue.press('Enter');
  await expect(screen.headline).toBeFocused();
  // Reopen the answer as a person would, from its Household row.
  await page.getByRole('link', { name: /^Partner Luca/ }).press('Enter');
  await page.getByRole('link', { name: /^What does Luca love/ }).press('Enter');
  await expect(setup.pressed).toHaveText([chosen[0], chosen[2]]);
});

test('plans ask who goes and which day as named radio groups', async ({ plans, page }) => {
  await editHousehold(page);
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
  await plans.open();
  await expect(plans.add).toBeEnabled();
  await plans.add.press('Enter');
  for (const name of ['Who goes', 'Every'])
    await expect(page.getByRole('radiogroup', { name, exact: true })).toBeVisible();
});
