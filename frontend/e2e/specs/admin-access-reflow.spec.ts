// Acceptance Test
// Traces to: L2-080, L2-085, L2-086
// Description: Admin sign-in recovery, the account menu, the member list, invitations and removal stay usable and accessible at 320 px and 200% zoom in each theme.
import { expect, test } from '../fixtures/admin';
import { appearances, expectReflow, reflowSizes } from '../fixtures/reflow';

const tom = 'tom@example.org';
const pending = {
  id: 'pending',
  name: 'Pat Taylor Featherstonehaugh-Montgomery',
  initials: 'PT',
  email: 'pat.taylor.featherstonehaugh@example.org',
  role: 'Editor' as const,
  lastSeen: 'Invited 1 Jun',
  pending: true,
};

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ shell }) => shell.view(size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      test('sign-in and each way to recover from it', async ({ api, signIn }) => {
        api.session.me = null;
        await signIn.visit();
        await expect(signIn.google).toBeEnabled();
        expect(await signIn.colourScheme()).toBe(theme);
        await expectReflow(signIn, 'Sign in', { 'Continue with Google': signIn.google });
        expect(await signIn.accessibilityIssues()).toEqual([]);
        for (const state of ['denied', 'error', 'expired', 'signed-out'] as const) {
          await signIn.visit(state);
          await expect(signIn.title).toBeVisible();
          const action = state === 'denied' ? signIn.switchAccount : signIn.google;
          await expectReflow(signIn, `Sign in, ${state}`, { [state]: action });
          expect(await signIn.accessibilityIssues(), state).toEqual([]);
        }
      });

      test('account menu, member list, invitation and removal', async ({
        api,
        accounts,
        shell,
      }) => {
        api.members.push(pending);
        await accounts.open();
        await expect(accounts.member(tom)).toBeVisible();
        expect(await accounts.colourScheme()).toBe(theme);
        await expectReflow(accounts, 'Member list', {
          'Invite admin': accounts.invite,
          Remove: accounts.remove(tom),
          'Cancel invite': accounts.cancelPending(pending.email),
          Resend: accounts.resend(pending.email),
        });
        // The dates are text in each row, so they must be inside it and not cut off (checked by expectReflow).
        await expect(accounts.memberDetail(pending.email, pending.lastSeen)).toBeVisible();
        expect(await accounts.accessibilityIssues()).toEqual([]);

        await shell.openAccount();
        await expect(shell.accountPanel).toBeVisible();
        await expectReflow(shell, 'Account menu', { 'Sign out': shell.signOutButton });
        expect(await shell.accessibilityIssues()).toEqual([]);
        await shell.dismissAccount();

        await accounts.startInvitation();
        await accounts.enterEmail('bad-address');
        await accounts.leaveEmail();
        await expect(accounts.alert).toContainText('Enter a valid email address');
        await expectReflow(accounts, 'Invitation with an error', {
          'Google account email': accounts.email,
          Cancel: accounts.cancelDialog,
        });
        expect(await accounts.accessibilityIssues()).toEqual([]);
        await accounts.enterEmail(tom);
        await expect(accounts.alert).toContainText('already an admin');
        await expectReflow(accounts, 'Invitation for an existing admin', {
          Cancel: accounts.cancelDialog,
        });
        expect(await accounts.accessibilityIssues()).toEqual([]);
        await accounts.cancel();

        await accounts.requestRemoval(tom);
        await expect(accounts.confirmation).toBeVisible();
        await expectReflow(accounts, 'Removal', {
          'Remove access': accounts.confirm,
          Cancel: accounts.cancelDialog,
        });
        expect(await accounts.accessibilityIssues()).toEqual([]);
      });

      test('a roster that cannot load offers a retry', async ({ api, accounts }) => {
        await api.failNext('admins', 503, 'Couldn’t load admins.');
        await accounts.open();
        await expect(accounts.alert).toContainText('Couldn’t load admins.');
        await expectReflow(accounts, 'Roster failure', { 'Try again': accounts.retry });
        expect(await accounts.accessibilityIssues()).toEqual([]);
      });
    });
  }
}
