// Acceptance Test
// Traces to: L2-113, L2-114, L2-119
// Description: Complete a Google round trip against a local API and persist the admin session.
import { expect, test } from '../fixtures/admin-local';

test('uses the admin session on reload and loses access after signing out', async ({
  signIn,
  shell,
}) => {
  await shell.open('/admins');
  await signIn.expectPath('/sign-in');
  await signIn.continueWithGoogle();
  await shell.expectPath('/events');
  await expect(shell.account).toHaveAccessibleName(/owner@example.org/);
  await shell.reload();
  await expect(shell.title).toHaveText('Events');
  await shell.openAccount();
  await shell.signOut();
  await signIn.expectPath('/sign-in?state=signed-out');
  await shell.open('/admins');
  await signIn.expectPath('/sign-in');
});
