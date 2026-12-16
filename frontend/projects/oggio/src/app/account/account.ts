import { NgTemplateOutlet, formatDate } from '@angular/common';
import { Component, LOCALE_ID, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ACCOUNTS } from '@oggio/api';
import { Alert, Button, Icon, PageHeading, Skeleton } from '@oggio/components';

/** L2-169: the one place a signed-in family sees its account and signs out of it. */
@Component({
  imports: [Alert, Button, Icon, NgTemplateOutlet, PageHeading, Skeleton],
  host: { class: 'og-ui' },
  selector: 'og-account',
  styleUrl: './account.scss',
  templateUrl: './account.html',
})
export class AccountPage {
  private readonly accounts = inject(ACCOUNTS);
  private readonly router = inject(Router);
  private readonly locale = inject(LOCALE_ID);

  protected readonly account = this.accounts.account;
  /** The read failed with something other than a signed-out answer (L2-177). */
  protected readonly failed = signal(false);
  /** A read that takes over 200 ms shows the skeleton. A faster one never flashes it. */
  protected readonly slow = signal(false);
  protected readonly signingOut = signal(false);
  protected readonly signOutFailed = signal(false);
  protected readonly photoFailed = signal(false);

  /** The name Google gave, or the part of the email before "@" when it gave none. */
  protected readonly name = computed(() => {
    const account = this.account();
    return account?.name.trim() || account?.email.split('@')[0] || '';
  });
  protected readonly initial = computed(() => Array.from(this.name())[0] ?? '');
  protected readonly photo = computed(() =>
    this.photoFailed() ? null : (this.account()?.pictureUrl ?? null),
  );
  /** L2-170: the day the account was created, "June 2", with the year when it is not this one. */
  protected readonly since = computed(() => {
    const created = new Date(this.account()?.createdAt ?? '');
    if (Number.isNaN(created.getTime())) return '';
    const sameYear = created.getFullYear() === new Date().getFullYear();
    return formatDate(created, sameYear ? 'MMMM d' : 'MMMM d, y', this.locale);
  });

  constructor() {
    void this.read();
  }

  /** Reads who is signed in. The guard has usually done so already, so nothing is asked twice. */
  protected async read(again = false) {
    this.failed.set(false);
    const timer = setTimeout(() => this.slow.set(true), 200);
    try {
      // L2-175: a session that ended sends the visitor to sign in once, and back here after.
      if (!(await this.accounts.identify(again))) await this.toSignIn();
    } catch {
      this.failed.set(true);
    } finally {
      clearTimeout(timer);
      this.slow.set(false);
    }
  }

  /** L2-171: ends this browser's session. The household stays on this browser. */
  protected async signOut() {
    if (this.signingOut()) return;
    this.signingOut.set(true);
    this.signOutFailed.set(false);
    try {
      await this.accounts.signOut();
      // Welcome says so once. Back from there meets the guard, never a kept copy of this page.
      await this.router.navigate(['/'], { info: 'signed-out' });
    } catch {
      this.signOutFailed.set(true);
      this.signingOut.set(false);
    }
  }

  private toSignIn() {
    return this.router.navigate(['/sign-in'], {
      queryParams: { return: '/account' },
      replaceUrl: true,
    });
  }
}
