// Acceptance Test
// Traces to: L2-010, L2-013, L2-015, L2-017, L2-022, L2-023, L2-080, L2-085, L2-086, L2-088
// Description: Choice and travel questions stay usable at 320 px and 200% zoom in each theme.
import type { Page } from '@playwright/test';
import { editHousehold, household, resumeSetup } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { appearances, expectReflow, reflowSizes, setView } from '../fixtures/reflow';
import type { SetupPage } from '../pages/setup';

/** Every answer and action is usable, and axe finds nothing. */
async function expectUsable(setup: SetupPage, place: string) {
  const ready = await setup.continue.isEnabled();
  await expectReflow(setup, place, {
    Back: setup.previous.or(setup.back),
    ...((await setup.radios.count()) ? { 'each answer': setup.radios } : {}),
    ...((await setup.options.count()) ? { 'each interest': setup.options } : {}),
    ...((await setup.more.count()) ? { 'More…': setup.more } : {}),
    ...((await setup.slider().count()) ? { slider: setup.slider() } : {}),
    ...((await setup.skip.count()) ? { Skip: setup.skip } : {}),
    ...(ready ? { Continue: setup.continue } : {}),
  });
  expect(await setup.accessibilityIssues(), place).toEqual([]);
}

/** A refusal is visible, announced and reachable from the control or its summary. */
async function expectRefusal(setup: SetupPage, page: Page, place: string) {
  await page.route(
    '**/api/steps/*',
    (route) => route.fulfill({ status: 400, json: { detail: 'Choose an option.' } }),
    { times: 1 },
  );
  await setup.continue.press('Enter');
  await expect(setup.alert, place).toHaveText('Choose an option.');
  const focus =
    (await setup.alert.getAttribute('tabindex')) === '-1' ? setup.alert : setup.continue;
  await expect(focus, place).toBeFocused();
  await expect(focus, place).toBeInViewport({ ratio: 1 });
  await expect(setup.alert, `${place}: the reason is in view`).toBeInViewport({ ratio: 1 });
  await expectUsable(setup, place + ' refused');
}

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ page }) => setView(page, size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      for (const [key, choice] of [
        ['about', 'Me, a partner and kids'],
        ['faith', 'Something else'],
        ['driving', 'Two or more'],
      ]) {
        test(key, async ({ setup, page }) => {
          await resumeSetup(page, key);
          await expect(setup.radios.first()).toBeVisible();
          expect(await setup.colourScheme()).toBe(theme);
          if (key === 'about') await setup.firstName.fill('Maya');
          await expect(setup.continue).toBeEnabled({ enabled: key !== 'faith' });
          await expectUsable(setup, 'On arrival');
          await setup.radio(choice).check();
          await expectUsable(setup, 'Chosen');
          if (key === 'about') {
            await page.route('**/api/steps/about', (route) =>
              route.fulfill({
                status: 400,
                json: {
                  detail: 'Some answers need another look.',
                  errors: { home: ["Choose who's at home."] },
                },
              }),
            );
            await setup.next();
            await expect(setup.choices("Who's at home?")).toHaveAccessibleDescription(
              "Choose who's at home.",
            );
            await expectUsable(setup, 'Home refused');
          } else await expectRefusal(setup, page, 'Choice');
        });
      }

      for (const key of ['partner', 'children']) {
        test(key, async ({ setup, page }) => {
          await resumeSetup(page, key, 'Bartholomew-Alexander');
          await setup.years.fill(key === 'partner' ? '38' : '8');
          await expect(setup.more).toHaveCount(0);
          await expectUsable(setup, 'Before choosing');
          await expect(setup.options).toHaveCount(16);
          await setup.options.last().press('Space');
          await expectUsable(setup, 'All sixteen');
          await expectRefusal(setup, page, 'Interests');
        });
      }

      test('travel, driving and walking', async ({ setup, page }) => {
        await resumeSetup(page, 'driving');
        const value = setup.travelValue;
        await expect(value).toHaveText('25 min');
        await expectUsable(setup, 'Driving');
        await setup.slider().press('End');
        await expect(value).toHaveText('60 min');
        await expect(value, 'the value is in view with the slider').toBeInViewport({ ratio: 1 });
        await expectRefusal(setup, page, 'Travel');
        await page.unrouteAll();
        await page.evaluate(() => sessionStorage.clear());
        await resumeSetup(page, 'driving', 'Luca', true);
        await expect(setup.slider("Furthest you'll travel")).toBeVisible();
        await setup.slider().press('Home');
        await expect(value).toHaveText('5 min');
        await expectUsable(setup, 'Walking');
      });

      test('changing saved choices and removing people', async ({
        household: screen,
        setup,
        page,
      }) => {
        const state = household();
        const changes = await editHousehold(page, state);
        const edit = screen.edit;
        for (const key of ['partner', 'driving', 'faith', 'about']) {
          await page.goto('/household/edit/' + key);
          await expect(edit.title).toBeVisible();
          if (key === 'faith') {
            await edit.radio('Catholic').press('Space');
            await expect(setup.skip).toHaveCount(0);
          }
          if (key === 'about') {
            await edit.radio('Just me').check();
            await expect(edit.main).toContainText('your partner and children');
          }
          await expectReflow(edit, 'Change ' + key, { Back: edit.up, Save: edit.save });
          expect(await edit.accessibilityIssues()).toEqual([]);
        }
        expect(changes).toEqual([]);
      });
    });
  }
}
