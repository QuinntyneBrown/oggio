// Acceptance Test
// Traces to: L2-080, L2-089
// Description: Text and control edges keep their contrast on every family screen in both themes.
import { expect, test } from '../fixtures/app';
import { expectContrast } from '../fixtures/contrast';
import { editHousehold, resumeSetup } from '../fixtures/household';
import { test as pages } from '../fixtures/pages';
import { openToday } from '../fixtures/today';

for (const colorScheme of ['light', 'dark'] as const) {
  for (const width of [390, 1280]) {
    test.describe(`${colorScheme} at ${width}px`, () => {
      test.use({ colorScheme, viewport: { width, height: 844 }, reducedMotion: 'reduce' });

      test('Welcome, privacy and public events', async ({ welcome, setup, page }) => {
        await welcome.open();
        await expect(welcome.findEvents).toBeVisible();
        await expectContrast(welcome, 'Welcome', ['Find events', 'Browse public events']);
        await welcome.start();
        await expect(setup.answer).toBeVisible();
        await setup.privacy.privacy.filter({ visible: true }).click();
        await expect(setup.privacy.dialog).toBeVisible();
        await expectContrast(welcome, 'Privacy', ['Cancel', 'Delete everything']);
        await page.goto('/explore');
        await expect(welcome.button('Check calendars')).toBeVisible();
        await expectContrast(welcome, 'Explore', ['Area', 'Open a calendar file']);
      });

      test('setup answers and an error', async ({ setup, page }) => {
        await resumeSetup(page, 'name');
        await expect(setup.answer).toBeVisible();
        await expectContrast(setup, 'Empty name', ['e.g. Maya', 'Your first name input']);
        await setup.enter('  ');
        await expect(setup.alert).toBeVisible();
        await expectContrast(setup, 'Name error', ['Add your first name so we know what to c']);
        for (const [key, named] of [
          // The edges of choices are asked for in the dark theme only.
          ['home', [colorScheme === 'dark' ? 'Just me option-card' : 'Just me']],
          ['partner-interests', ['Painting', 'More…']],
          ['faith', ['Catholic']],
          ['location', ['Use my location']],
          ['travel', ['Round the corner']],
        ] as const) {
          await page.unroute('**/api/household');
          await resumeSetup(page, key);
          await expect(setup.current).toBeVisible();
          await expect(setup.continue).toBeVisible();
          if (key === 'home') await setup.radio('Just me').check();
          if (key === 'partner-interests') await setup.toggle('Painting');
          await expectContrast(setup, key, [...named]);
        }
      });

      pages('Today in each state', async ({ today, page }) => {
        for (const [state, named] of [
          ['default', ['Verified today', 'Dinosaur dig and Lego build', 'Add to today’s plans']],
          ['edge', ['Check price']],
          ['empty', ['Nothing worth going out for today.']],
          ['error', ['We couldn’t check today’s plans.']],
          ['success', ['OK']],
        ] as const) {
          await page.unrouteAll();
          await openToday(page, state);
          await expect(today.page.getByText(named[0]).first()).toBeVisible();
          await expectContrast(today, 'Today ' + state, [...named]);
        }
      });

      test.describe('completed household', () => {
        test.use({ complete: true });

        test('week, month, Household and plans', async ({ ahead, household, plans, page }) => {
          await ahead.open();
          await expect(ahead.days).toHaveCount(7);
          await expectContrast(ahead, 'Next 7 days', ['Next 7 days']);
          await ahead.button('How sure?').click();
          await expect(page.getByRole('dialog')).toBeVisible();
          await expectContrast(ahead, 'How sure', ['Verified', 'Likely', 'Early look']);
          await ahead.button('Got it').click();
          await ahead.month.click();
          await expect(ahead.picker.getByRole('button').first()).toBeVisible();
          await expectContrast(ahead, 'Next 30 days', ['Next 30 days']);
          await editHousehold(page);
          await expect(household.headline).toBeVisible();
          await expectContrast(household, 'Household', ['Delete everything']);
          await page.unroute('**/api/household');
          await plans.open();
          await expect(plans.empty).toBeVisible();
          await plans.add.click();
          await expect(plans.editor.activity).toBeVisible();
          await expectContrast(plans, 'Plan editor', [
            'Who goes',
            'Everyone',
            'Swimming lesson, church, soccer…',
          ]);
          await plans.editor.addPlan({ name: 'Swim team' });
          await expect(plans.message).toBeVisible();
          await expectContrast(plans, 'Plans', ['Swim team', 'See week']);
        });
      });
    });
  }
}
