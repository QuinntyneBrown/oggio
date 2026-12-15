// Acceptance Test
// Traces to: L2-085, L2-088, L2-118
// Description: Invite and remove admins while restricting changes to owners.
import { expect, test } from '../fixtures/admin';

const priya = 'priya@example.org';
const tom = 'tom@example.org';
const pending = {
  id: 'pending',
  name: 'Pat Taylor',
  initials: 'PT',
  email: 'pat@example.org',
  role: 'Editor' as const,
  lastSeen: 'Invited 1 Jun',
  pending: true,
};
const newcomer = 'new@example.org';
const signIn = 'https://admin.oggio.ca/sign-in';

test('shows the roster with the current owner protected and pending actions by member', async ({
  accounts,
  api,
}) => {
  api.members.push(pending);
  const release = await api.hold('admins');
  try {
    await accounts.open();
    await expect(accounts.title).toHaveText('Admins');
    await expect(accounts.status).toContainText('Loading admins');
    await expect(accounts.invite).toBeDisabled();
  } finally {
    release();
  }
  await expect(accounts.members).toHaveCount(3);
  await expect(accounts.invite).toBeEnabled();
  await expect(accounts.member(priya)).toContainText('Priya Shah');
  await expect(accounts.member(priya)).toContainText('(you)');
  await expect(accounts.member(priya)).toContainText('Owner can’t be removed');
  await expect(accounts.remove(priya)).toHaveCount(0);
  await expect(accounts.member(tom)).toContainText('Tom Okafor');
  await expect(accounts.memberDetail(tom, 'Editor')).toBeVisible();
  await expect(accounts.remove(tom)).toHaveAccessibleName('Remove Tom Okafor');
  await expect(accounts.memberDetail(pending.email, 'Invited')).toBeVisible();
  await expect(accounts.resend(pending.email)).toBeEnabled();
  await expect(accounts.remove(pending.email)).toHaveCount(0);
  for (const width of [320, 390, 768, 1024, 1039, 1040, 1280]) {
    await accounts.fit(width);
    await expect(accounts.memberDetail(priya, 'Owner')).toBeVisible();
    await expect(accounts.memberDetail(priya, 'Now')).toBeVisible();
    await expect(accounts.memberDetail(tom, 'Yesterday')).toBeVisible();
    await expect(accounts.memberDetail(pending.email, pending.lastSeen)).toBeVisible();
    await accounts.checkAccessibility();
  }
});

test('keeps times and actions in view beside a long name and email', async ({ accounts, api }) => {
  const long = {
    ...pending,
    id: 'long',
    name: 'Bartholomew-Alexander Featherstonehaugh',
    email: 'bartholomew.alexander.featherstonehaugh.events.team@example-community-centre.org',
  };
  api.members.push(long);
  await accounts.open();
  for (const width of [320, 390, 768, 1024, 1039, 1040, 1280]) {
    await accounts.fit(width);
    await expect(accounts.memberDetail(long.email, long.lastSeen)).toBeInViewport({ ratio: 1 });
    await expect(accounts.resend(long.email)).toBeInViewport({ ratio: 1 });
    await expect(accounts.cancelPending(long.email)).toBeInViewport({ ratio: 1 });
  }
});

test('retries an unavailable roster before enabling invitations and distinguishes an empty response', async ({
  accounts,
  api,
}) => {
  await api.failNext('admins');
  await accounts.open();
  await expect(accounts.alert).toContainText('Couldn’t load admins.');
  await expect(accounts.invite).toBeDisabled();
  await expect(accounts.members).toHaveCount(0);
  await accounts.retryRoster();
  await expect(accounts.member(tom)).toBeVisible();
  await expect(accounts.alert).toBeHidden();
  await expect(accounts.invite).toBeEnabled();
  api.members.length = 0;
  await accounts.reload();
  await expect(accounts.members).toHaveText('No admins found.');
  await expect(accounts.member(tom)).toHaveCount(0);
});

test('validates an invitation, saves the chosen role, resends and cancels it', async ({
  accounts,
  api,
}) => {
  await accounts.open();
  await accounts.fit(1280);
  await accounts.startInvitation();
  await expect(accounts.editor).toBeChecked();
  await expect(accounts.send).toBeDisabled();
  await accounts.submitEmail();
  await expect(accounts.invitation).toBeVisible();
  await accounts.enterEmail('bad-address');
  await accounts.leaveEmail();
  await expect(accounts.alert).toContainText('Enter a valid email address');
  await expect(accounts.email).toHaveAttribute('aria-invalid', 'true');
  await accounts.submitEmail();
  await accounts.enterEmail('TOM@example.org');
  await expect(accounts.alert).toContainText('already an admin');
  await expect(accounts.send).toBeDisabled();
  await accounts.submitEmail();
  expect(api.requests).not.toContain('POST /api/admin/admins');
  await accounts.enterEmail(newcomer);
  await accounts.chooseOwner();
  await accounts.checkAccessibility();
  await api.failNext('admins', 409, 'Check the member list again.');
  await accounts.sendInvitation();
  await expect(accounts.alert).toContainText('Check the member list again');
  await expect(accounts.email).toHaveValue(newcomer);
  await expect(accounts.owner).toBeChecked();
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

test('explains both roles and resets cancelled or dismissed invitation drafts', async ({
  accounts,
  api,
}) => {
  api.members.push(pending);
  await accounts.open();
  await accounts.fit(1280);
  await accounts.openInvitationByKeyboard();
  await expect(accounts.invitation).toContainText(
    'They’ll get an email and sign in with this Google account.',
  );
  await expect(accounts.editor).toHaveAccessibleName(
    /Editor Manages event images and picks the home page event/,
  );
  await expect(accounts.owner).toHaveAccessibleName(
    /Owner Everything an editor can do, plus inviting and removing admins/,
  );
  await accounts.enterEmail(pending.email.toUpperCase());
  await expect(accounts.alert).toContainText(pending.email + ' is already an admin.');
  await accounts.submitEmail();
  await expect(accounts.send).toBeDisabled();
  await accounts.enterEmail(newcomer);
  await accounts.leaveEmail();
  await expect(accounts.role).toBeVisible();
  await expect(accounts.editor).toBeFocused();
  await accounts.chooseOwnerByKeyboard();
  await expect(accounts.owner).toBeChecked();
  await expect(accounts.editor).not.toBeChecked();
  await accounts.escapeDialog();
  await expect(accounts.invitation).toBeHidden();
  await expect(accounts.invite).toBeFocused();
  await accounts.startInvitation();
  await expect(accounts.editor).toBeChecked();
  await expect(accounts.email).toHaveValue('');
  await expect(accounts.alert).toHaveCount(0);
  await accounts.cancel();
  await expect(accounts.invitation).toBeHidden();
  await accounts.startInvitation();
  await accounts.close();
  await expect(accounts.invitation).toBeHidden();
  await accounts.startInvitation();
  await expect(accounts.invitation).toBeVisible();
  await accounts.clickOutsideDialog();
  await expect(accounts.invitation).toBeHidden();
  expect(api.requests).not.toContain('POST /api/admin/admins');
});

test('submits the default Editor once with Enter and guards dismissal while sending', async ({
  accounts,
  api,
}) => {
  await accounts.open();
  await accounts.startInvitation();
  await accounts.enterEmail(newcomer);
  const release = await api.hold('admins');
  try {
    await accounts.submitEmail();
    await expect(accounts.send).toHaveAttribute('aria-busy', 'true');
    await expect(accounts.send).toBeDisabled();
    await expect(accounts.cancelDialog).toBeDisabled();
    await expect(accounts.closeDialog).toBeDisabled();
    await accounts.submitEmail();
    await accounts.escapeDialog();
    await expect(accounts.invitation).toBeVisible();
  } finally {
    release();
  }
  await expect(accounts.invitation).toBeHidden();
  await expect(accounts.status).toContainText(
    'Invite sent. They can sign in with Google once they accept.',
  );
  await expect(accounts.member(newcomer)).toContainText('Invited');
  expect(api.members.at(-1)).toMatchObject({ email: newcomer, role: 'Editor', pending: true });
  expect(api.requests).toEqual([
    'GET /api/admin/session',
    'GET /api/admin/admins',
    'POST /api/admin/admins',
  ]);
  await accounts.dismissNotice();
  await expect(accounts.status).toBeHidden();
  await accounts.reload();
  await expect(accounts.member(newcomer)).toContainText('Invited');
});

test('recovers failed resend and cancellation on the intended pending account', async ({
  accounts,
  api,
}) => {
  const other = { ...pending, id: 'other', email: 'other@example.org', name: 'Another invitee' };
  api.members.push(pending, other);
  await accounts.open();
  await api.failNext('admins/pending/resend');
  await accounts.resendInvitation(pending.email);
  await expect(accounts.alert).toContainText('Couldn’t save your changes.');
  await expect(accounts.status).toHaveCount(0);
  await expect(accounts.resend(pending.email)).toBeEnabled();
  const release = await api.hold('admins/pending/resend');
  try {
    await accounts.resendInvitation(pending.email);
    await expect(accounts.resend(pending.email)).toBeDisabled();
    await expect(accounts.cancelPending(pending.email)).toBeDisabled();
    await expect(accounts.remove(tom)).toBeDisabled();
    await expect(accounts.invite).toBeDisabled();
  } finally {
    release();
  }
  await expect(accounts.status).toContainText('Invite sent again.');
  await expect(accounts.alert).toHaveCount(0);
  await accounts.dismissNotice();
  await api.failNext('admins/pending', 403);
  await accounts.cancelInvitation(pending.email);
  await expect(accounts.alert).toContainText('You don’t have permission');
  await expect(accounts.member(pending.email)).toContainText('Invited');
  await accounts.cancelInvitation(pending.email);
  await expect(accounts.status).toContainText('Invitation cancelled.');
  await expect(accounts.alert).toHaveCount(0);
  await expect(accounts.member(pending.email)).toHaveCount(0);
  await expect(accounts.member(other.email)).toContainText('Invited');
  expect(api.requests).toContain('POST /api/admin/admins/pending/resend');
  expect(api.requests).toContain('DELETE /api/admin/admins/pending');
});

test('requires confirmation to remove a member and keeps their account when the request fails', async ({
  accounts,
  api,
}) => {
  await accounts.open();
  await accounts.requestRemoval(tom);
  await expect(accounts.confirmation).toHaveAccessibleName('Remove Tom Okafor?');
  await expect(accounts.confirmation).toContainText(tom);
  await expect(accounts.confirmation).toContainText('The images they uploaded stay.');
  await accounts.checkAccessibility();
  await accounts.clickOutsideDialog();
  await expect(accounts.confirmation).toBeVisible();
  await accounts.escapeDialog();
  await expect(accounts.remove(tom)).toBeFocused();
  await accounts.requestRemoval(tom);
  await accounts.cancel();
  await expect(accounts.confirmation).toBeHidden();
  expect(api.requests).not.toContain('DELETE /api/admin/admins/a2');
  await accounts.requestRemoval(tom);
  await api.failNext('admins/a2', 403);
  await accounts.removeMember();
  await expect(accounts.alert).toContainText('permission');
  expect(api.members).toHaveLength(2);
  await expect(accounts.confirmation).toBeVisible();
  const release = await api.hold('admins/a2');
  try {
    await accounts.removeMember();
    await expect(accounts.confirm).toHaveAttribute('aria-busy', 'true');
    await expect(accounts.cancelDialog).toBeDisabled();
    await expect(accounts.closeDialog).toBeDisabled();
    await accounts.escapeDialog();
    await expect(accounts.confirmation).toBeVisible();
  } finally {
    release();
  }
  await expect(accounts.status).toContainText('Tom Okafor can no longer sign in');
  await expect(accounts.member(tom)).toHaveCount(0);
  await expect(accounts.member(priya)).toBeVisible();
  await expect(accounts.remove(priya)).toHaveCount(0);
  await expect(accounts.confirmation).toBeHidden();
  expect(api.requests).toEqual([
    'GET /api/admin/session',
    'GET /api/admin/admins',
    'DELETE /api/admin/admins/a2',
  ]);
});

test('grants access and copies the sign-in link when email is off', async ({ accounts, api }) => {
  api.session.emailInvites = false;
  await accounts.open();
  await accounts.startInvitation();
  await expect(accounts.invitation).toContainText('Email delivery is off');
  await expect(accounts.send).toHaveCount(0);
  await expect(accounts.grant).toBeDisabled();
  await accounts.enterEmail(newcomer);
  await accounts.grantAccess();
  await expect(accounts.status).toHaveText('Access granted. Share the sign-in link with them.');
  await expect(accounts.copyLink(newcomer)).toBeVisible();
  await expect(accounts.resend(newcomer)).toHaveCount(0);
  const copied = await accounts.copyInvitationLink(newcomer, 'granted');
  await expect(accounts.status).toHaveText('Sign-in link copied.');
  expect(copied).toEqual([signIn]);
  expect(api.requests).toEqual([
    'GET /api/admin/session',
    'GET /api/admin/admins',
    'POST /api/admin/admins',
  ]);
});

test('offers a dismissible manual link when the browser blocks copying', async ({
  accounts,
  api,
}) => {
  api.session.emailInvites = false;
  api.members.push(pending);
  await accounts.open();
  const copied = await accounts.copyInvitationLink(pending.email, 'denied');
  await expect(accounts.alert).toHaveText('Share this sign-in link with them — ' + signIn);
  expect(copied).toEqual([]);
  await expect(accounts.status).toHaveCount(0);
  await accounts.dismissNotice();
  await expect(accounts.alert).toBeHidden();
  await expect(accounts.member(pending.email)).toContainText('Invited');
  expect(api.requests).toEqual(['GET /api/admin/session', 'GET /api/admin/admins']);
});

test('allows an editor to read the roster without granting membership controls', async ({
  accounts,
  api,
}) => {
  api.session.me = api.members[1];
  api.members.push(pending);
  await accounts.open();
  await expect(accounts.member(tom)).toContainText('(you)');
  await expect(accounts.member(priya)).not.toContainText('(you)');
  await expect(accounts.member(pending.email)).toContainText('Invited');
  for (const width of [320, 1039, 1040]) {
    await accounts.fit(width);
    await expect(accounts.memberDetail(priya, 'Now')).toBeVisible();
    await expect(accounts.memberDetail(pending.email, pending.lastSeen)).toBeVisible();
    await expect(accounts.management).toHaveCount(0);
  }
  await accounts.checkAccessibility();
});

test('links each email error to its field, keeps it current and clears it when fixed', async ({
  accounts,
}) => {
  await accounts.open();
  await accounts.openInvitationByKeyboard();
  await expect(accounts.email).toHaveAccessibleDescription('');
  expect(await accounts.unlabelledFields()).toEqual([]);
  await accounts.enterEmail('bad-address');
  await accounts.leaveEmail();
  await expect(accounts.email).toHaveAccessibleDescription('Enter a valid email address.');
  await accounts.enterEmail(tom);
  await expect(accounts.email).toHaveAccessibleDescription(tom + ' is already an admin.');
  await expect(accounts.alert).toHaveCount(1);
  await accounts.enterEmail(newcomer);
  await expect(accounts.alert).toHaveCount(0);
  await expect(accounts.email).toHaveAccessibleDescription('');
  await expect(accounts.email).not.toHaveAttribute('aria-invalid');
  expect(await accounts.brokenDescriptions()).toEqual([]);
});
