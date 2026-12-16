// Acceptance Test
// Traces to: L2-010, L2-020, L2-080, L2-085, L2-086, L2-088
// Description: Name, age and location questions stay usable at 320 px and 200% zoom in each theme.
import type { Page } from '@playwright/test';
import { answerLocation } from '../fixtures/geolocation';
import { editHousehold, resumeSetup } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { appearances, expectReflow, reflowSizes, setView } from '../fixtures/reflow';
import type { SetupPage } from '../pages/setup';

/** Refuse the next saved answer with the API's words, or as if the connection failed. */
async function refuse(page: Page, detail?: string) {
  await page.route(
    '**/api/steps/*',
    (route) => route.fulfill({ status: detail ? 400 : 503, json: { detail } }),
    { times: 1 },
  );
}

/** The question, its field and its actions are usable, and any error shows beside the field. */
async function expectUsable(setup: SetupPage, place: string, error?: string) {
  const actions = {
    'the field': setup.answer,
    Back: setup.previous.or(setup.back),
    ...((await setup.continue.isEnabled()) ? { Continue: setup.continue } : {}),
    ...((await setup.useMyLocation.count()) ? { 'Use my location': setup.useMyLocation } : {}),
  };
  await expectReflow(setup, place, actions);
  if (error) {
    const field = (await setup.years.count()) ? setup.years : setup.answer;
    await expect(setup.alert, place).toHaveText(error, { useInnerText: true });
    await field.focus();
    await expect(field, place).toBeInViewport({ ratio: 1 });
    await expect(setup.alert, `${place}: the error is in view with its field`).toBeInViewport({
      ratio: 1,
    });
  }
  expect(await setup.accessibilityIssues(), place).toEqual([]);
}

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ page }) => setView(page, size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      test('name', async ({ setup, page }) => {
        await resumeSetup(page, 'about');
        await expect(setup.answer).toBeVisible();
        expect(await setup.colourScheme()).toBe(theme);
        await expectUsable(setup, 'Empty name');
        await setup.radio('Just me').check();
        await setup.answer.fill('  ');
        await setup.answer.press('Enter');
        await expect(setup.alert).toBeVisible();
        const blank = 'Add your first name so we know what to call you.';
        await expectUsable(setup, 'Blank name', blank);
        await setup.answer.fill('Bartholomew-Alexander Featherstonehaugh');
        await setup.radio('Just me').check();
        await refuse(page);
        await setup.answer.press('Enter');
        await expect(setup.alert).toBeVisible();
        await expectUsable(
          setup,
          'Failed save',
          'Couldn’t save. Please try again. Your answer is still here.',
        );
        await expect(setup.answer).toHaveValue('Bartholomew-Alexander Featherstonehaugh');
        // Continue can be a screen below the name, so a failure there scrolls its message into view.
        await refuse(page);
        await setup.continue.press('Enter');
        await expect(setup.alert, 'Failed save from Continue').toBeInViewport({ ratio: 1 });
        await expect(setup.alert).toBeFocused();
      });

      for (const [key, value, detail] of [
        ['partner', '12', 'Enter an age from 18 to 120.'],
        ['children', '40', 'Enter an age from 0 to 17.'],
      ]) {
        test(key, async ({ setup, page }) => {
          await resumeSetup(page, key, 'Bartholomew-Alexander');
          await expect(setup.years).toBeVisible();
          await expectUsable(setup, 'Empty age');
          await setup.years.fill(value);
          await setup.years.press('Tab');
          await expect(setup.alert).toBeVisible();
          await expectUsable(setup, 'Refused age', detail);
          await setup.years.fill(key === 'partner' ? '39' : '9');
          await expect(setup.alert).toHaveCount(0);
          await expectUsable(setup, 'Corrected age');
        });
      }

      test('city or postal code', async ({ setup, page }) => {
        await resumeSetup(page, 'location');
        await expect(setup.place).toBeVisible();
        await expectUsable(setup, 'Empty place');
        await setup.place.fill('Springfield');
        const detail = 'Try a supported city, postal code or device location.';
        await refuse(page, detail);
        await setup.place.press('Enter');
        await expect(setup.alert).toBeVisible();
        await expectUsable(setup, 'Unsupported place', detail);
      });

      test('device location denied, unanswered, not found and then found', async ({
        setup,
        page,
      }) => {
        await answerLocation(page, 'denied');
        await resumeSetup(page, 'location');
        await expect(setup.place).toBeVisible();
        const refused =
          "Your browser didn't share a location. Type your city above instead — it works just as well.";
        await setup.useMyLocation.press('Enter');
        await expect(setup.alert).toBeVisible();
        // The button was disabled while it waited, so focus moves to the field that still works.
        await expect(setup.place).toBeFocused();
        await expectUsable(setup, 'Denied', refused);

        await answerLocation(page, 'silent');
        await setup.useMyLocation.press('Enter');
        await expect(setup.alert).toHaveCount(0);
        await expect(setup.button('Finding you…')).toBeVisible();
        await expectReflow(setup, 'Waiting', {});
        await expect(setup.alert).toBeVisible();
        await expect(setup.place).toBeFocused();
        await expectUsable(setup, 'No answer', refused);

        await answerLocation(page, 'found');
        await page.route('**/api/location', (route) => route.fulfill({ status: 503 }), {
          times: 1,
        });
        await setup.useMyLocation.press('Enter');
        const missing = 'Couldn’t find your location. Try again or enter a city or postal code.';
        await expect(setup.alert).toHaveText(missing);
        await expect(setup.place).toBeFocused();
        await expectUsable(setup, 'Not found', missing);

        await page.route('**/api/location', (route) =>
          route.fulfill({ json: { placeName: 'Ottawa' } }),
        );
        await setup.useMyLocation.press('Enter');
        await expect(setup.text('Found you near Ottawa')).toBeVisible();
        await expect(setup.useMyLocation).toBeFocused();
        await expectUsable(setup, 'Found');
      });

      test('changing a saved name, age and location', async ({ household, page }) => {
        await editHousehold(page);
        const edit = household.edit;
        for (const [key, field] of [
          ['about', edit.yourName],
          ['children', edit.age],
          ['location', edit.city],
        ] as const) {
          await page.goto('/household/edit/' + key);
          if (key === 'children') await edit.child('Leo').click();
          await expect(field).toBeVisible();
          await expectReflow(edit, 'Change ' + key, {
            Back: edit.up,
            Field: field,
            Save: edit.save,
          });
          expect(await edit.accessibilityIssues()).toEqual([]);
        }
      });
    });
  }
}
