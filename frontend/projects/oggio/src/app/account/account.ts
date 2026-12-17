import { NgTemplateOutlet, formatDate } from '@angular/common';
import {
  Component,
  DestroyRef,
  DOCUMENT,
  type ElementRef,
  LOCALE_ID,
  afterRenderEffect,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { ACCOUNTS, FAMILY } from '@oggio/api';
import { AccountAvatar, Alert, Button, Icon, PageHeading, RowLink, Skeleton } from '@oggio/components';
import { googleArrival } from '../auth/google-trip';
import { Devices } from './devices';
import { MorningPick } from './morning-pick';
import { YourData } from './your-data';

/** L2-169: the one place a signed-in family sees its account and signs out of it. */
@Component({
  imports: [
    AccountAvatar,
    Alert,
    Button,
    Icon,
    Devices,
    MorningPick,
    NgTemplateOutlet,
    PageHeading,
    RowLink,
    Skeleton,
    YourData,
  ],
  host: {
    class: 'og-ui',
    '(window:pagehide)': 'pause()',
    '(window:pageshow)': 'visibility()',
    '(document:visibilitychange)': 'visibility()',
  },
  selector: 'og-account',
  styleUrl: './account.scss',
  templateUrl: './account.html',
})
export class AccountPage {
  private readonly accounts = inject(ACCOUNTS);
  private readonly family = inject(FAMILY);
  private readonly router = inject(Router);
  private readonly locale = inject(LOCALE_ID);
  private readonly document = inject(DOCUMENT);
  private readonly lifetime = inject(DestroyRef);
  private readonly manage = viewChild<ElementRef<HTMLAnchorElement>>('manage');
  private restoreManage = false;
  private paused = false;
  private request = 0;

  protected readonly ready = computed(() => this.family.state()?.next === null);
  protected readonly account = this.accounts.account;
  /** The read failed with something other than a signed-out answer (L2-177). */
  protected readonly failed = signal(false);
  /** A read that takes over 200 ms shows the skeleton. A faster one never flashes it. */
  protected readonly slow = signal(false);
  protected readonly signingOut = signal(false);
  protected readonly signOutFailed = signal(false);

  /** The name Google gave, or the part of the email before "@" when it gave none. */
  protected readonly name = computed(() => {
    const account = this.account();
    return account?.name.trim() || account?.email.split('@')[0] || '';
  });
  /** L2-170: the day the account was created, "June 2", with the year when it is not this one. */
  protected readonly since = computed(() => {
    const created = new Date(this.account()?.createdAt ?? '');
    if (Number.isNaN(created.getTime())) return '';
    const sameYear = created.getFullYear() === new Date().getFullYear();
    return formatDate(created, sameYear ? 'MMMM d' : 'MMMM d, y', this.locale);
  });

  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');

  constructor() {
    void this.read();
    this.accounts.sessionChanges.pipe(takeUntilDestroyed()).subscribe(() => {
      this.pause();
      this.visibility();
    });
    afterRenderEffect(() => {
      const link = this.manage()?.nativeElement;
      if (link && this.restoreManage) {
        this.restoreManage = false;
        link.focus({ preventScroll: true });
      }
    });
    // L2-175: signing in from this page's redirect loads it anew. The heading then takes the
    // focus that arriving from another page of the app gives it.
    if (inject(googleArrival) && !this.router.currentNavigation()?.previousNavigation) {
      const arrival = effect(() => {
        const heading = this.heading()?.nativeElement;
        if (!heading) return;
        heading.focus({ preventScroll: true });
        arrival.destroy();
      });
    }
  }

  /** An inactive tab or cached page may be restored after the browser changed accounts. */
  protected pause() {
    if (this.paused) return;
    this.paused = true;
    this.request++;
    this.restoreManage = this.document.activeElement === this.manage()?.nativeElement;
    this.accounts.invalidate();
    this.family.invalidate();
  }

  protected visibility() {
    if (this.document.visibilityState === 'hidden') return this.pause();
    if (!this.paused || this.signingOut()) return;
    this.paused = false;
    void this.read(false, true);
  }

  /** Reads who is signed in. The guard has usually done so already, so nothing is asked twice. */
  protected async read(again = false, restored = false) {
    const request = ++this.request;
    const current = () =>
      !this.lifetime.destroyed && request === this.request && !this.signingOut();
    this.failed.set(false);
    const timer = setTimeout(() => {
      if (current()) this.slow.set(true);
    }, 200);
    try {
      // L2-175: a session that ended sends the visitor to sign in once, and back here after.
      const account = await this.accounts.identify(again);
      if (!current()) return;
      if (!account) await this.toSignIn();
      else if (restored || again) await this.family.restore().catch(() => undefined);
    } catch {
      if (current()) this.failed.set(true);
    } finally {
      clearTimeout(timer);
      if (current()) this.slow.set(false);
    }
  }

  /** L2-171: keep the result on screen if a shell link was followed during sign-out. */
  canLeave() {
    return !this.signingOut() || this.router.currentNavigation()?.extras.info === 'signed-out';
  }

  /** L2-171: ends this browser's session. The household stays on this browser. */
  protected async signOut() {
    if (this.signingOut()) return;
    this.signingOut.set(true);
    this.signOutFailed.set(false);
    try {
      await this.accounts.signOut();
      // L2-160: the anonymous cookie may open a different household on this browser.
      this.family.invalidate();
      // Welcome says so once. Back from there meets the guard, never a kept copy of this page.
      await this.router.navigate(['/'], { info: 'signed-out' });
    } catch {
      if (this.lifetime.destroyed) return;
      this.signOutFailed.set(true);
      this.signingOut.set(false);
      // A sibling change or an in-flight 401 can retire the account while sign-out waits.
      if (this.paused) this.visibility();
      else if (!this.account() && !this.failed()) await this.read(false, true);
    }
  }

  private toSignIn() {
    return this.router.navigate(['/sign-in'], {
      queryParams: { return: '/account' },
      replaceUrl: true,
    });
  }
}
