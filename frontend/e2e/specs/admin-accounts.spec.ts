// Acceptance Test
// Traces to: L2-118
// Description: Invite and remove admins while restricting changes to owners.
import { expect, test } from '../fixtures/admin';

test('validates an invitation, saves the chosen role, resends and cancels it', async ({
  admin,
  page,
}) => {
  await admin.open('/admins');
  await expect(admin.text('Owner can’t be removed')).toBeVisible();
  for (const width of [320, 390, 768, 1024, 1280]) await admin.fit(width);
  await admin.checkAccessibility();
  await admin.button('Invite admin').click();
  const invite = page.getByRole('dialog', { name: 'Invite an admin' });
  const email = invite.getByRole('textbox', { name: 'Google account email' });
  await expect(invite.getByRole('radio', { name: /Editor/ })).toBeChecked();
  await expect(admin.button('Send invite')).toBeDisabled();
  await email.fill('bad-address');
  await email.press('Tab');
  await expect(admin.alert).toContainText('Enter a valid email address');
  await email.fill('TOM@example.org');
  await expect(admin.alert).toContainText('already an admin');
  await expect(admin.button('Send invite')).toBeDisabled();
  await email.fill('new@example.org');
  await invite.getByRole('radio', { name: /Owner/ }).check();
  await admin.checkAccessibility();
  await admin.failNext('admins', 409, 'Check the member list again.');
  await admin.button('Send invite').click();
  await expect(admin.alert).toContainText('Check the member list again');
  await expect(email).toHaveValue('new@example.org');
  await admin.button('Send invite').click();
  await expect(admin.status).toContainText('Invite sent');
  const pending = page.getByRole('listitem').filter({ hasText: 'new@example.org' });
  await expect(pending).toContainText('Invited');
  expect(admin.api.members.at(-1)?.role).toBe('Owner');
  await admin.button('Resend').click();
  await expect(admin.status).toContainText('Invite sent again');
  await admin.button('Cancel invite').click();
  await expect(admin.status).toContainText('Invitation cancelled');
  await expect(pending).toHaveCount(0);
  expect(admin.api.requests).toContain('POST /api/admin/admins/new/resend');
  expect(admin.api.requests).toContain('DELETE /api/admin/admins/new');
});

test('requires confirmation to remove a member and keeps their account when the request fails', async ({
  admin,
}) => {
  await admin.open('/admins');
  const remove = admin.button('Remove Tom Okafor');
  await remove.click();
  await expect(admin.confirmation).toContainText('tom@example.org');
  await admin.button('Cancel').click();
  await expect(admin.confirmation).toBeHidden();
  expect(admin.api.requests).not.toContain('DELETE /api/admin/admins/a2');
  await remove.click();
  await admin.failNext('admins/a2', 403);
  await admin.button('Remove access').click();
  await expect(admin.alert).toContainText('permission');
  expect(admin.api.members).toHaveLength(2);
  await admin.button('Remove access').click();
  await expect(admin.status).toContainText('Tom Okafor can no longer sign in');
  await expect(admin.text('tom@example.org')).toHaveCount(0);
});

test('offers a shareable sign-in link when email is off', async ({ admin, page }) => {
  admin.api.session.emailInvites = false;
  await admin.open('/admins');
  await admin.button('Invite admin').click();
  await expect(page.getByText(/Email delivery is off/)).toBeVisible();
  await page.getByRole('textbox', { name: 'Google account email' }).fill('new@example.org');
  await admin.button('Grant access').click();
  await expect(admin.status).toContainText('Access granted');
  await expect(admin.button('Copy link')).toBeVisible();
  await expect(admin.button('Resend')).toHaveCount(0);
});

test('allows an editor to read the roster without granting membership controls', async ({
  admin,
  page,
}) => {
  admin.api.session.me = admin.api.members[1];
  admin.api.members.push({
    ...admin.api.members[1],
    id: 'pending',
    name: 'Pat',
    email: 'pat@example.org',
    pending: true,
  });
  await admin.open('/admins');
  await expect(admin.text('Invited')).toBeVisible();
  await expect(
    page.getByRole('button', { name: /Invite admin|Remove |Resend|Cancel invite/ }),
  ).toHaveCount(0);
  await admin.checkAccessibility();
});
