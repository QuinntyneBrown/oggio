// Acceptance Test
// Traces to: L2-001, L2-002, L2-004, L2-080, L2-085, L2-086
// Description: Welcome and recovery stay usable and accessible at 320 px and 200% zoom in each theme.
import { expect, test } from '../fixtures/app';
import { household } from '../fixtures/household';
import { test as pages } from '../fixtures/pages';
import { appearances, expectReflow, reflowSizes, setView } from '../fixtures/reflow';

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ page }) => setView(page, size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      test('first visit', async ({ welcome }) => {
        await welcome.open();
        await expect(welcome.headline).toHaveCount(1);
        expect(await welcome.colourScheme()).toBe(theme);
        await expectReflow(welcome, 'Welcome', {
          'Find events': welcome.button('Find events'),
          'Browse public events': welcome.link('Browse public events'),
        });
        expect(await welcome.accessibilityIssues()).toEqual([]);
      });

      for (const name of ['Maya', 'Bartholomew-Alexander Featherstonehaugh']) {
        pages(`return of ${name}, and a failed Start over`, async ({ welcome, page }) => {
          const state = household();
          state.next = 'faith';
          state.steps.find((step) => step.key === 'name')!.values = [name];
          await page.route('**/api/household', (route) =>
            route.request().method() === 'DELETE'
              ? route.fulfill({ status: 503 })
              : route.fulfill({ json: state }),
          );
          await welcome.open();
          await expect(welcome.welcomeBack(name)).toBeVisible();
          expect(await welcome.colourScheme()).toBe(theme);
          const actions = {
            'Carry on': welcome.button('Carry on'),
            'Start over': welcome.button('Start over'),
            'Browse public events': welcome.link('Browse public events'),
          };
          await expectReflow(welcome, 'Resume', actions);
          expect(await welcome.accessibilityIssues()).toEqual([]);
          await welcome.startOver.press('Enter');
          await expect(welcome.alert).toBeVisible();
          await expectReflow(welcome, 'Failed Start over', actions);
          expect(await welcome.accessibilityIssues()).toEqual([]);
        });
      }

      test('Unavailable', async ({ unavailable, page }) => {
        await page.goto(unavailable.path);
        await expect(unavailable.headline).toBeVisible();
        expect(await unavailable.colourScheme()).toBe(theme);
        await expectReflow(unavailable, 'Unavailable', {
          'Try again': unavailable.tryAgain,
          'Browse public events': unavailable.link('Browse public events'),
        });
        expect(await unavailable.accessibilityIssues()).toEqual([]);
      });

      test.describe('after deletion', () => {
        test.use({ complete: true });

        test('the confirmation leaves every action usable', async ({
          household: screen,
          welcome,
        }) => {
          await screen.open();
          await screen.privacy.eraseHousehold();
          await expect(welcome.deleted).toBeVisible();
          // The message leaves after five seconds unless the pointer rests on it.
          await welcome.deleted.hover();
          // The chosen theme goes with the household, so the device decides again (L2-109.6).
          expect(await welcome.colourScheme()).toBe(appearance.device);
          await expectReflow(welcome, 'Deleted', {
            Dismiss: welcome.button('Dismiss'),
            'Find events': welcome.button('Find events'),
            'Browse public events': welcome.link('Browse public events'),
          });
          await expect(welcome.deleted).toBeVisible();
          expect(await welcome.accessibilityIssues()).toEqual([]);
        });
      });
    });
  }
}
