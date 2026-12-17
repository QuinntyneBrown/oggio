import { expect } from '@playwright/test';
import { AdminPage } from './admin';

/** Account-specific actions stay scoped to the intended member and open dialog. */
export class AdminAccountsPage extends AdminPage {
  readonly invite = this.button('Invite admin');
  readonly invitation = this.page.getByRole('dialog', { name: 'Invite an admin' });
  readonly email = this.invitation.getByRole('textbox', { name: 'Google account email' });
  readonly role = this.invitation.getByRole('radiogroup', { name: 'Role' });
  readonly editor = this.invitation.getByRole('radio', { name: /^Editor/ });
  readonly owner = this.invitation.getByRole('radio', { name: /^Owner/ });
  readonly send = this.invitation.getByRole('button', { name: 'Send invite' });
  readonly grant = this.invitation.getByRole('button', { name: 'Grant access' });
  /** Beside the alert, not in it, so a screen reader hears only the words. */
  readonly retry = this.button('Try again');
  readonly closeDialog = this.button('Close');
  readonly cancelDialog = this.button('Cancel');
  readonly confirm = this.confirmation.getByRole('button', { name: 'Remove access' });
  /** The result message. Progress is announced separately. */
  readonly notice = this.status.filter({ has: this.button('Dismiss') });
  readonly members = this.main.getByRole('listitem');
  readonly management = this.main.getByRole('button', {
    name: /Invite admin|Remove |Resend|Cancel invite|Copy link/,
  });

  override open() {
    return super.open('/admins');
  }

  member(email: string) {
    return this.members.filter({ has: this.text(email) });
  }

  memberDetail(email: string, value: string) {
    return this.member(email).getByText(value, { exact: true });
  }
  retryRoster() {
    return this.retry.click();
  }
  async openInvitationByKeyboard() {
    // The button waits for the list, and a key press on a disabled button is lost.
    await expect(this.invite).toBeEnabled();
    await this.invite.press('Enter');
  }
  chooseOwnerByKeyboard() {
    return this.editor.press('ArrowDown');
  }
  submitEmail() {
    return this.email.press('Enter');
  }
  escapeDialog() {
    return this.page.keyboard.press('Escape');
  }
  clickOutsideDialog() {
    return this.invitation.or(this.confirmation).click({ position: { x: 2, y: 2 } });
  }
  close() {
    return this.closeDialog.click();
  }
  cancel() {
    return this.cancelDialog.click();
  }
  dismissNotice() {
    return this.button('Dismiss').click();
  }
  startInvitation() {
    return this.invite.click();
  }
  enterEmail(value: string) {
    return this.email.fill(value);
  }
  leaveEmail() {
    return this.email.press('Tab');
  }
  chooseOwner() {
    return this.owner.check();
  }
  sendInvitation() {
    return this.send.click();
  }
  grantAccess() {
    return this.grant.click();
  }

  /** Replace the browser clipboard for this document only, before using Copy link. */
  async copyInvitationLink(email: string, permission: 'granted' | 'denied') {
    await this.page.evaluate((permission) => {
      const writes: string[] = [];
      Object.defineProperty(navigator, 'clipboard', {
        value: {
          writes,
          async writeText(text: string) {
            if (permission === 'denied')
              throw new DOMException('Clipboard blocked', 'NotAllowedError');
            writes.push(text);
          },
        },
      });
    }, permission);
    await this.copyLink(email).press('Enter');
    return this.page.evaluate(
      () => (navigator.clipboard as Clipboard & { writes: string[] }).writes,
    );
  }
  copyLink(email: string) {
    return this.member(email).getByRole('button', { name: 'Copy link' });
  }
  resend(email: string) {
    return this.member(email).getByRole('button', { name: 'Resend' });
  }
  resendInvitation(email: string) {
    return this.resend(email).click();
  }
  cancelPending(email: string) {
    return this.member(email).getByRole('button', { name: 'Cancel invite' });
  }
  cancelByKeyboard(email: string) {
    return this.cancelPending(email).press('Enter');
  }
  cancelInvitation(email: string) {
    return this.cancelPending(email).click();
  }
  remove(email: string) {
    return this.member(email).getByRole('button', { name: /^Remove / });
  }
  requestRemoval(email: string) {
    return this.remove(email).click();
  }
  openRemovalByKeyboard(email: string) {
    return this.remove(email).press('Enter');
  }
  removeByKeyboard() {
    return this.confirm.press('Enter');
  }
  removeMember() {
    return this.confirm.click();
  }
}
