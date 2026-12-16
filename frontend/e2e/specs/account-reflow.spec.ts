// Acceptance Test
// Traces to: L2-085, L2-086, L2-155, L2-156, L2-157, L2-158, L2-164, L2-166, L2-167, L2-178, L2-179
// Description: The sign-in pages and My Account stay usable and accessible at 320 px and 200% zoom in each theme.
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { household } from '../fixtures/household';
import { test as pages } from '../fixtures/pages';
import { appearances, expectReflow, reflowSizes, setView } from '../fixtures/reflow';
import { SignInPage } from '../pages/sign-in';

/** Sixty characters, the longest address the pages must hold without cutting it off. */
const longEmail = 'anastasia.marguerite.fontaine.lefebvre.rossi@example-mail.com';
const long = {
  ...maya,
  name: 'Anastasia-Marguerite Fontaine-Lefebvre-Rossi',
  email: longEmail,
};

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ page }) => setView(page, size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      pages('sign-up, and a sign-in that Google did not finish', async ({ page }) => {
        const screen = new SignInPage(page);
        await screen.serve({ start: () => new Promise<void>(() => {}) });
        await screen.open('sign-up');
        await expect(screen.title).toHaveText('Get a pick for your family, every day');
        expect(await screen.colourScheme()).toBe(theme);
        const actions = {
          'Back to oggio.app': screen.home,
          Back: screen.back,
          Google: screen.google,
        };
        await expectReflow(screen, 'Sign up', {
          ...actions,
          'Sign in': screen.link('Sign in'),
          terms: screen.terms,
          'privacy policy': screen.privacy,
        });
        expect(await screen.accessibilityIssues()).toEqual([]);
        await screen.open('sign-in', '?state=cancelled');
        await expect(screen.alert).toBeVisible();
        await expectReflow(screen, 'Cancelled', { ...actions, 'Sign up': screen.link('Sign up') });
        expect(await screen.accessibilityIssues()).toEqual([]);
        await screen.google.press('Enter');
        await expect(screen.alert).toHaveCount(0);
        await expect(screen.google).toHaveAccessibleName('Waiting for Google…');
        await expect(screen.google).toBeFocused();
        await expectReflow(screen, 'Waiting', { ...actions, 'Sign up': screen.link('Sign up') });
        expect(await screen.accessibilityIssues()).toEqual([]);
      });

      pages('a sign-in with no account for a long email', async ({ page }) => {
        const screen = new SignInPage(page);
        await screen.serve({
          pendingEmail: longEmail,
          start: (route) => route.fulfill({ status: 429, json: {} }),
        });
        await screen.open('sign-in', '?state=no-account');
        await expect(screen.title).toHaveText('No Oggio account for that email yet');
        const actions = {
          Back: screen.back,
          'Sign up with that email': screen.accept,
          'Use another Google account': screen.google,
        };
        await expectReflow(screen, 'No account', actions);
        expect(await screen.accessibilityIssues()).toEqual([]);
        await screen.google.press('Enter');
        await expect(screen.alert).toHaveText('Too many tries. Wait a minute, then try again.');
        await expectReflow(screen, 'Limited', actions);
        expect(await screen.accessibilityIssues()).toEqual([]);
        await page.route('**/api/auth/pending/accept', () => new Promise<void>(() => {}));
        await screen.accept.press('Space');
        const finishing = screen.button('Signing you in…');
        await expect(finishing).toBeFocused();
        await expectReflow(screen, 'Finishing', { Back: screen.back, finishing });
        expect(await screen.accessibilityIssues()).toEqual([]);
      });

      for (const mode of ['sign-in', 'sign-up'] as const) {
        pages(`${mode} errors have one announcement and keyboard recovery`, async ({ page }) => {
          const screen = new SignInPage(page);
          await screen.serve({ start: () => new Promise<void>(() => {}) });
          const other = screen.link(mode === 'sign-in' ? 'Sign up' : 'Sign in');
          for (const [state, message] of [
            [
              'cancelled',
              'The Google window closed before you finished. Try again when you’re ready.',
            ],
            ['error', 'Google sign-in didn’t finish. Please try again.'],
            ['failing', 'Couldn’t sign you in right now. Please try again in a moment.'],
            ['limited', 'Too many tries. Wait a minute, then try again.'],
            [
              'unconfigured',
              'Google sign-in isn’t available yet. You can keep using Oggio without an account.',
            ],
          ]) {
            const off = state === 'unconfigured';
            if (off) await screen.serve({ configured: false });
            await screen.open(mode, off ? '' : '?state=' + state);
            await expect(screen.alert).toHaveText([message]);
            await expect(screen.alert.locator('og-icon svg')).toBeVisible();
            expect(
              await screen.alert.evaluate(
                (el) =>
                  !!el.parentElement!.closest(
                    '[aria-live], [role="status"], [role="alert"], [role="log"]',
                  ),
              ),
            ).toBe(false);
            await expect(screen.google).toBeEnabled({ enabled: !off });
            if (!off) await expect(screen.google).toBeFocused();
            expect(await screen.alert.ariaSnapshot()).toContain(message);
            expect(await screen.accessibilityIssues()).toEqual([]);
            expect(await screen.colourScheme()).toBe(theme);
            await expectReflow(
              screen,
              state,
              off
                ? { Back: screen.back, other }
                : { Back: screen.back, Google: screen.google, other },
            );
            if (off) {
              await other.press('Enter');
              await expect(screen.title).toBeFocused();
            } else {
              await screen.google.press('Space');
              await expect(screen.google).toBeFocused();
              await expect(screen.google).toHaveAccessibleName('Waiting for Google…');
              await expect(screen.alert).toHaveCount(0);
              await expect(screen.status).toHaveText(['Waiting for Google']);
            }
          }
        });
      }

      pages('sign-in switched off', async ({ page }) => {
        const screen = new SignInPage(page);
        await screen.serve({ configured: false });
        await screen.open('sign-in');
        await expect(screen.alert).toBeVisible();
        await expectReflow(screen, 'Switched off', { Back: screen.back });
        expect(await screen.accessibilityIssues()).toEqual([]);
      });

      test.describe('with a finished household', () => {
        test.use({ complete: true });

        test('My Account with a long name and email', async ({ account, page }) => {
          await signedIn(page, long);
          await account.open();
          await expect(account.title).toHaveText(long.name);
          expect(await account.colourScheme()).toBe(theme);
          await expectReflow(account, 'My Account', {
            'My account': account.accountEntry,
            'Manage on Google': account.manage,
            'Sign out': account.signOut,
          });
          expect(await account.accessibilityIssues()).toEqual([]);
        });
      });

      pages('My Account when it cannot load', async ({ account, page }) => {
        await page.route('**/api/household', (route) => route.fulfill({ json: household(true) }));
        await signedIn(page, maya, (route) => route.fulfill({ status: 500, json: {} }));
        await account.open();
        await expect(account.alert).toBeVisible();
        await expectReflow(account, 'Failed read', {
          'Try again': account.tryAgain,
          'Sign out': account.signOut,
        });
        expect(await account.accessibilityIssues()).toEqual([]);
      });
    });
  }
}
