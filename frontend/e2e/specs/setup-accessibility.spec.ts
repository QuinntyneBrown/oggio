// Acceptance Test
// Traces to: L2-014, L2-015, L2-016, L2-224, L2-225, L2-231
// Description: Answer, correct and edit a group with the keyboard and one announcement per change.
import type { Locator } from '@playwright/test';
import { expectHeard, recordAnnouncements, takeHeard } from '../fixtures/announcements';
import { editGroups, resumeSetup } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { mockPlans } from '../fixtures/plans';
import { restoreGroup } from '../fixtures/saved-setup';
import type { SetupPage } from '../pages/setup';

test.use({ reducedMotion: 'reduce' });
test.beforeEach(async ({ page, setup }) => {
  await recordAnnouncements(page);
  await setup.recordMotion();
});

async function tabThrough(setup: SetupPage, ...order: Locator[]) {
  for (const field of order) {
    await setup.tab();
    await expect(field).toBeFocused();
    await expect(field).toBeInViewport({ ratio: 1 });
  }
}

/** Back and then Privacy come before the answers (L2-231). */
async function begin(setup: SetupPage) {
  await setup.current.press('Shift+Tab');
  await expect(setup.privacy.privacy).toBeFocused();
  await setup.key('Shift+Tab');
  await expect(setup.previous).toBeFocused();
  await setup.tab();
  await expect(setup.privacy.privacy).toBeFocused();
  await takeHeard(setup);
}

for (const [key, name, selected, alternate] of [
  ['about', "Who's at home?", 'Me, a partner and kids', 'Just me'],
  ['faith', 'Does your family follow a faith?', 'Catholic', 'Jewish'],
  ['driving', 'Cars in the household', 'One', 'Two or more'],
] as const) {
  test('choose ' + key + ' with one tab stop and the arrow keys', async ({ setup }) => {
    await restoreGroup(setup, key);
    const group = setup.choices(name);
    await expect(group).toHaveAccessibleName(name);
    await expect(setup.text(name).first()).toBeVisible();
    await begin(setup);
    const choice = setup.radio(selected);
    if (key === 'about') await tabThrough(setup, setup.firstName);
    await tabThrough(setup, choice);
    await expect(choice).toBeChecked();
    await setup.key('ArrowRight');
    const other = setup.radio(alternate);
    await expect(other).toBeFocused();
    await expect(other).toBeChecked();
    await expect(choice).not.toBeChecked();
    await setup.rendered();
    await choice.click();
    await expect(choice).toBeChecked();
    await setup.rendered();
    // Press on the radio itself: a click and a separate key can race for focus.
    await choice.press('Space');
    if (key === 'faith') {
      await expect(choice).not.toBeChecked();
      await choice.press('Space');
      await tabThrough(setup, setup.skip);
    }
    await expect(choice).toBeChecked();
    if (key === 'driving') {
      await tabThrough(setup, setup.slider());
      await setup.motion();
      await setup.key('ArrowRight');
      await expect(setup.slider()).toHaveValue('30');
      await setup.page.waitForTimeout(100);
      expect(await setup.motion()).toEqual([]);
    }
    await tabThrough(setup, setup.continue);
  });
}

test('read one age and one count per change, including the last chip removed', async ({
  setup,
  page,
}) => {
  await resumeSetup(page, 'partner');
  await expect(setup.current).toBeFocused();
  await begin(setup);
  await tabThrough(setup, setup.personName);
  await setup.personName.fill('Luca');
  await expect(setup.hint).toBeHidden();
  await tabThrough(setup, setup.years, setup.older);
  await expect(setup.years).toHaveAccessibleName('How old is Luca?');
  // Passing an empty age on the way to "+" is not an error yet.
  await expectHeard(setup, []);
  await setup.key('Enter');
  await expectHeard(setup, ['live: 18']);
  await setup.key('Space');
  await expectHeard(setup, ['live: 19']);
  await setup.younger.press('Space');
  await expectHeard(setup, ['live: 18']);
  await tabThrough(setup, setup.years, setup.older, setup.option('Animals'));
  for (const [name, count, message] of [
    ['Animals', '1 picked', '1 interest picked for Luca'],
    ['Books', '2 picked', '2 interests picked for Luca'],
    ['Animals', '1 picked', '1 interest picked for Luca'],
    ['Books', 'Pick any', ''],
  ]) {
    await setup.option(name).press('Space');
    await expect(setup.interestCount).toHaveText(count);
    if (message) {
      await expect(setup.hint).toHaveText(message);
      await expect(setup.hint).toBeVisible();
    } else await expect(setup.hint).toBeHidden();
    await expectHeard(setup, [message ? 'status: ' + message : 'live: Pick any']);
  }
  await setup.older.focus();
  await tabThrough(setup, ...(await setup.options.all()), setup.continue);
});

test('keeps focus on Back when selected before the new child renders', async ({ setup }) => {
  await restoreGroup(setup, 'children');
  const previous = await setup.previous.elementHandle();
  await setup.addChild.evaluate((button, back) => {
    (button as HTMLButtonElement).click();
    back.focus();
  }, previous);
  await expect(setup.childCards).toHaveCount(3);
  await expect(setup.previous).toBeFocused();
});

test('closed children leave the tab order, each open form has one summary', async ({
  setup,
  page,
}) => {
  await restoreGroup(setup, 'children');
  await begin(setup);
  const [leo, ada] = await setup.childCards.all();
  await expect(setup.hint).toHaveText('Added so far: Leo, 8 · Ada, 5');
  await tabThrough(setup, leo, ada);
  await expect(leo).toHaveAttribute('aria-expanded', 'false');
  await expect(ada).toHaveAttribute('aria-expanded', 'true');
  await setup.motion();
  await setup.key('Space');
  await expect(ada).toHaveAttribute('aria-expanded', 'false');
  await expect(setup.personName).toHaveCount(0);
  await tabThrough(setup, setup.addChild, setup.continue);
  await leo.press('Enter');
  await expect(leo).toHaveAttribute('aria-expanded', 'true');
  await expect(setup.childPanel).toHaveId((await leo.getAttribute('aria-controls'))!);
  await expect(setup.years).toHaveAccessibleName('How old is Leo?');
  await tabThrough(setup, setup.personName, setup.younger, setup.years, setup.older);
  expect(await setup.motion()).toEqual([]);
  await takeHeard(setup);
  await setup.key('Enter');
  await expectHeard(setup, ['status: Added so far: Leo, 9 · Ada, 5']);
  await tabThrough(setup, setup.option('Animals'));
  await setup.key('Space');
  await expectHeard(setup, ['live: 2 picked']);
  await setup.removeChild('Leo').press('Enter');
  await expectHeard(setup, ['status: Added so far: Ada, 5']);
  await setup.addChild.press('Enter');
  await expect(setup.personName).toBeFocused();
  await takeHeard(setup);
  await setup.personName.fill('Jo');
  await expectHeard(setup, ['status: Added so far: Ada, 5 · Jo']);
  await setup.years.fill('21');
  // "+" must be off before Tab, or focus lands on it and is lost as it turns off.
  await expect(setup.older).toBeDisabled();
  await setup.tab();
  const message = 'Enter an age from 0 to 17.';
  await expect(setup.years).toHaveAttribute('aria-invalid', 'true');
  await expect(setup.years).toHaveAccessibleDescription(message);
  await expectHeard(setup, ['alert: ' + message]);
  expect(await page.evaluate(() => document.activeElement?.tagName)).toBe('BUTTON');
});

test('announce summary and rejected fields exactly once, type a correction', async ({
  setup,
  page,
}) => {
  await restoreGroup(setup, 'about');
  const detail = 'Some answers need another look.';
  const name = 'Enter just a first name.';
  const home = 'Choose an option.';
  await page.route('**/api/steps/about', (route) =>
    route.fulfill({ status: 400, json: { detail, errors: { name: [name], home: [home] } } }),
  );
  await takeHeard(setup);
  await setup.continue.press('Enter');
  await expect(setup.alert.first()).toBeFocused();
  await expectHeard(setup, [
    'status: Saving…',
    'alert: ' + detail,
    'alert: ' + name,
    'alert: ' + home,
  ]);
  for (const [field, message] of [
    [setup.firstName, name],
    [setup.choices("Who's at home?"), home],
  ] as const) {
    await expect(field).toHaveAttribute('aria-invalid', 'true');
    await expect(field).toHaveAccessibleDescription(message);
  }
  await setup.firstName.fill('Jo');
  await expect(setup.firstName).not.toHaveAttribute('aria-invalid', 'true');
  await expectHeard(setup, []);
});

test('prime the live region before the first plan and announce every new count once', async ({
  page,
  setup,
}) => {
  await page.setViewportSize({ width: 1280, height: 850 });
  await mockPlans(page, [], true);
  await setup.open('commitments');
  await expect(setup.noPlans).toBeEnabled();
  await expect(setup.hint).toBeHidden();
  const region = setup.footer.locator('[role=status][aria-atomic=true]');
  await expect(region).toHaveCount(1);
  await expect(region).toHaveAttribute('aria-live', 'polite');
  const original = await region.elementHandle();
  for (const [index, name] of ['Choir', 'Swimming'].entries()) {
    await setup.plans.fill({ name });
    await takeHeard(setup);
    await setup.plans.add.press('Enter');
    const message = index ? '2 plans saved' : '1 plan saved';
    await expect(setup.plans.note).toHaveText(message);
    await expectHeard(setup, ['status: ' + message]);
    expect(await original!.evaluate((node) => node.isConnected)).toBe(true);
  }
});

test('edit just the driving answer and return to Household by keyboard', async ({
  page,
  household,
}) => {
  const writes = await editGroups(page);
  const edit = household.edit;
  await household.row('Getting about One car · up to 25 min').press('Enter');
  await edit.radio('One').press('ArrowLeft');
  await expect(edit.radio('None')).toBeChecked();
  await page.keyboard.press('Tab');
  await expect(edit.distance).toBeFocused();
  await edit.distance.press('ArrowRight');
  await edit.save.press('Enter');
  await expect(household.headline).toBeVisible();
  await expect(household.saved).toBeVisible();
  expect(writes).toEqual([['driving', { cars: 0, minutes: 30 }]]);
});
