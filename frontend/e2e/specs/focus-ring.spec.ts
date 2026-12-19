// Acceptance Test
// Traces to: L2-087, L2-089, L2-167, L2-173, L2-179, L2-247
// Description: Every family control shows its whole focus ring at 3:1 or more in both themes.
import { signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { openResults } from '../fixtures/events';
import { expectClearFocus, expectClearRing } from '../fixtures/focus-ring';
import { resumeSetup } from '../fixtures/household';
import { test as pages } from '../fixtures/pages';
import { openToday } from '../fixtures/today';
import { SignInPage } from '../pages/sign-in';

for (const colorScheme of ['light', 'dark'] as const) {
  for (const width of [390, 1280]) {
    const look = {
      colorScheme,
      reducedMotion: 'reduce' as const,
      deviceScaleFactor: 2,
      viewport: { width, height: 844 },
    };
    test.describe(`${colorScheme} at ${width}px`, () => {
      // Each stop takes two screenshots.
      test.use(look);
      test.slow();

      test('Welcome and public events', async ({ welcome, explore, page }) => {
        await welcome.open();
        await expect(welcome.findEvents).toBeVisible();
        await expectClearFocus(page, 'Welcome', ['Find events', 'Browse public events']);
        await openResults(explore);
        await expectClearFocus(page, 'Explore', ['Area', 'Find events', 'Day', 'Free only']);
      });

      test('setup fields, errors and chosen answers', async ({ setup, page }) => {
        await resumeSetup(page, 'about');
        await setup.enter('  ');
        await expect(setup.alert).toHaveText([
          'Add your first name so we know what to call you.',
          "Choose who's at home.",
        ]);
        await expectClearFocus(page, 'Name with an error', ['Continue']);
        await page.unroute('**/api/household');
        await resumeSetup(page, 'about');
        await setup.radios.first().check();
        await expectClearFocus(page, 'Chosen card', ['Just me', 'Continue']);
        await page.unroute('**/api/household');
        await resumeSetup(page, 'partner');
        await setup.toggle('Painting');
        await expectClearFocus(page, 'Chosen chip', ['Painting', 'Animals']);
        await page.unroute('**/api/household');
        await resumeSetup(page, 'driving');
        await expect(setup.slider()).toBeVisible();
        await expectClearFocus(page, 'Slider', ['Continue']);
      });

      pages('Today with two picks', async ({ today, page }) => {
        await openToday(page, 'default');
        await expect(today.heading('Dinosaur dig and Lego build')).toBeVisible();
        await expectClearFocus(page, 'Today', ['More for Animal tales storytime']);
        // The pick's menu holds the rest of its controls (L2-237).
        // Opened from the keyboard, the menu shows where focus is.
        await today.more('Animal tales storytime').focus();
        await page.keyboard.press('Enter');
        const items = today.menu('Animal tales storytime').getByRole('menuitem');
        await expect(items.first()).toBeFocused();
        for (let i = 0; i < (await items.count()); i++) {
          await expect(items.nth(i)).toBeFocused();
          await expectClearRing(page, 'Today menu item ' + (i + 1));
          await page.keyboard.press('ArrowDown');
        }
      });

      pages('sign-up, a message and the no-account choice', async ({ page }) => {
        const screen = new SignInPage(page);
        await screen.serve({ pendingEmail: 'maya.rossi@gmail.com' });
        await screen.open('sign-up');
        await expect(screen.google).toBeVisible();
        await expectClearFocus(page, 'Sign up', [
          'Back',
          'Sign up with Google',
          'Sign in',
          'terms',
          'privacy policy',
        ]);
        await screen.open('sign-in', '?state=cancelled');
        await expect(screen.alert).toBeVisible();
        await expectClearFocus(page, 'Sign in, cancelled', ['Sign in with Google', 'Sign up']);
        await screen.open('sign-in', '?state=no-account');
        await expect(screen.accept).toBeVisible();
        await expectClearFocus(page, 'No account', ['Sign up with', 'Use another Google account']);
      });

      test.describe('completed household', () => {
        test.use({ complete: true });

        test('My Account and the avatar that leads to it', async ({ account, page }) => {
          await signedIn(page);
          await account.open();
          await expect(account.title).toHaveText('Maya Rossi');
          await expectClearFocus(page, 'My Account', [
            'My account',
            'Manage on Google',
            'Sign out',
          ]);
        });

        test('week, month and Household', async ({ ahead, household, page }) => {
          await ahead.open();
          await expect(ahead.days).toHaveCount(7);
          await expectClearFocus(page, 'Next 7 days', [width < 992 ? 'How sure?' : 'Find outings']);
          await ahead.month.click();
          await expect(page.locator('.cal__day, .calendar button').first()).toBeVisible();
          await expectClearFocus(page, 'Next 30 days', ['Find outings', 'Sunday 12 July']);
          await household.open();
          await expect(household.headline).toBeVisible();
          await expectClearFocus(page, 'Household', ['Delete everything']);
        });

        test('plan editor and its message', async ({ plans, page }) => {
          await plans.open();
          await expect(plans.empty).toBeVisible();
          await plans.add.press('Enter');
          await expect(plans.editor.activity).toBeVisible();
          await plans.editor.activity.fill('Swim team');
          await plans.editor.every.selectOption('Wednesday');
          await expectClearFocus(page, 'Plan editor', ['Every', 'From', 'Until', 'Add plan']);
          await plans.editor.addPlan({ name: 'Swim team' });
          await expect(plans.message).toBeVisible();
          await plans.message.hover();
          await expectClearFocus(page, 'Plans message', [
            'Sitter date',
            'Record date',
            'See week',
            'Dismiss',
          ]);
        });
      });
    });
  }
}
