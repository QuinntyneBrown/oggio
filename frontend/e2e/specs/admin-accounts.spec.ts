// Acceptance Test
// Traces to: L2-118
// Description: Invite and remove admins while restricting changes to owners.
import { expect, test } from '../fixtures/admin-accounts';

const tom = 'tom@example.org';
const newcomer = 'new@example.org';

test('validates an invitation, saves the chosen role, resends and cancels it', async ({
  accounts,
  api,
}) => {
  await accounts.open();
  await expect(accounts.member('priya@example.org')).toContainText('Owner can’t be removed');
  for (const width of [320, 390, 768, 1024, 1280]) await accounts.fit(width);
  await accounts.checkAccessibility();
  await accounts.startInvitation();
  await expect(accounts.editor).toBeChecked();
  await expect(accounts.send).toBeDisabled();
  await accounts.enterEmail('bad-address');
  await accounts.leaveEmail();
  await expect(accounts.alert).toContainText('Enter a valid email address');
  await accounts.enterEmail('TOM@example.org');
  await expect(accounts.alert).toContainText('already an admin');
  await expect(accounts.send).toBeDisabled();
  await accounts.enterEmail(newcomer);
  await accounts.chooseOwner();
  await accounts.checkAccessibility();
  await api.failNext('admins', 409, 'Check the member list again.');
  await accounts.sendInvitation();
  await expect(accounts.alert).toContainText('Check the member list again');
  await expect(accounts.email).toHaveValue(newcomer);
  await accounts.sendInvitation();
  await expect(accounts.status).toContainText('Invite sent');
  await expect(accounts.member(newcomer)).toContainText('Invited');
  expect(api.members.at(-1)?.role).toBe('Owner');
  await accounts.resendInvitation(newcomer);
  await expect(accounts.status).toContainText('Invite sent again');
  await accounts.cancelInvitation(newcomer);
  await expect(accounts.status).toContainText('Invitation cancelled');
  await expect(accounts.member(newcomer)).toHaveCount(0);
  expect(api.requests).toContain('POST /api/admin/admins/new/resend');
  expect(api.requests).toContain('DELETE /api/admin/admins/new');
});

test('requires confirmation to remove a member and keeps their account when the request fails', async ({
  accounts,
  api,
}) => {
  await accounts.open();
  await accounts.requestRemoval(tom);
  await expect(accounts.confirmation).toContainText(tom);
  await accounts.keepMember();
  await expect(accounts.confirmation).toBeHidden();
  expect(api.requests).not.toContain('DELETE /api/admin/admins/a2');
  await accounts.requestRemoval(tom);
  await api.failNext('admins/a2', 403);
  await accounts.removeMember();
  await expect(accounts.alert).toContainText('permission');
  expect(api.members).toHaveLength(2);
  await accounts.removeMember();
  await expect(accounts.status).toContainText('Tom Okafor can no longer sign in');
  await expect(accounts.member(tom)).toHaveCount(0);
});

test('offers a shareable sign-in link when email is off', async ({ accounts, api }) => {
  api.session.emailInvites = false;
  await accounts.open();
  await accounts.startInvitation();
  await expect(accounts.invitation).toContainText('Email delivery is off');
  await accounts.enterEmail(newcomer);
  await accounts.grantAccess();
  await expect(accounts.status).toContainText('Access granted');
  await expect(accounts.copyLink(newcomer)).toBeVisible();
  await expect(accounts.resend(newcomer)).toHaveCount(0);
});

test('allows an editor to read the roster without granting membership controls', async ({
  accounts,
  api,
}) => {
  api.session.me = api.members[1];
  api.members.push({
    ...api.members[1],
    id: 'pending',
    name: 'Pat',
    email: 'pat@example.org',
    pending: true,
  });
  await accounts.open();
  await expect(accounts.member('pat@example.org')).toContainText('Invited');
  await expect(accounts.management).toHaveCount(0);
  await accounts.checkAccessibility();
});
