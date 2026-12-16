import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { ACCOUNTS, type DeviceSession } from '@oggio/api';
import { Alert, Button, Dialog, Icon, Skeleton } from '@oggio/components';
import { deviceNames } from './device-names';
import { AccountMessages } from './account-messages';
import { lastActive } from './last-active';

interface Row extends DeviceSession {
  when: string;
  label: string;
}

/** L2-197 and L2-206: where this account is signed in, read on each visit and never polled. */
@Component({
  selector: 'og-devices',
  imports: [Alert, Button, Dialog, Icon, Skeleton, AccountMessages],
  templateUrl: './devices.html',
  styleUrl: './devices.scss',
})
export class Devices {
  private readonly accounts = inject(ACCOUNTS);
  private readonly router = inject(Router);
  private readonly lifetime = inject(DestroyRef);
  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');
  private attempt = 0;
  private timer?: ReturnType<typeof setTimeout>;

  protected readonly rows = signal<Row[] | undefined>(undefined);
  protected readonly failed = signal(false);
  /** A read that finishes quickly never flashes a skeleton (L2-206). */
  protected readonly slow = signal(false);

  protected readonly others = computed(() => this.rows()?.filter((row) => !row.current) ?? []);
  protected readonly names = computed(() => deviceNames(this.others().map((row) => row.name)));
  protected readonly asking = signal(false);
  protected readonly ending = signal(false);
  protected readonly refused = signal(false);
  private readonly messages = viewChild.required(AccountMessages);
  private readonly injector = inject(Injector);

  constructor() {
    void this.read();
    this.accounts.sessionChanges.pipe(takeUntilDestroyed()).subscribe(() => void this.read());
    this.lifetime.onDestroy(() => clearTimeout(this.timer));
  }

  protected retry() {
    // The button goes away with the alert, so focus waits on the heading.
    this.heading().nativeElement.focus();
    void this.read();
  }

  protected ask() {
    this.refused.set(false);
    this.asking.set(true);
  }

  protected async signOutOthers() {
    if (this.ending()) return;
    this.ending.set(true);
    this.refused.set(false);
    try {
      const left = await this.accounts.revokeOthers();
      if (this.lifetime.destroyed) return;
      this.ending.set(false);
      this.asking.set(false);
      this.show(left);
      // Close the modal and restore focus before the live region announces the result.
      afterNextRender(
        () => {
          this.heading().nativeElement.focus();
          this.messages().say('success', 'Signed out of your other devices.');
        },
        { injector: this.injector },
      );
    } catch (e) {
      if (this.lifetime.destroyed) return;
      this.ending.set(false);
      if (e instanceof HttpErrorResponse && e.status === 401) return this.toSignIn();
      this.refused.set(true);
    }
  }

  private show(sessions: DeviceSession[]) {
    this.rows.set(
      sessions.map((session) => {
        const when = lastActive(session.lastActiveAt, session.current);
        const label = [session.name, session.place, when, session.current && 'This device']
          .filter(Boolean)
          .join(', ');
        return { ...session, when, label };
      }),
    );
  }

  private async toSignIn() {
    this.accounts.invalidate();
    await this.router.navigate(['/sign-in'], {
      queryParams: { return: '/account' },
      replaceUrl: true,
    });
  }

  private async read() {
    const attempt = ++this.attempt;
    this.rows.set(undefined);
    this.failed.set(false);
    this.slow.set(false);
    clearTimeout(this.timer);
    this.timer = setTimeout(() => this.slow.set(true), 200);
    try {
      const sessions = await this.accounts.sessions();
      if (attempt !== this.attempt || this.lifetime.destroyed) return;
      // This browser is always in its own list; without it the answer cannot be trusted.
      if (!sessions.some((session) => session.current)) return this.failed.set(true);
      this.show(sessions);
    } catch (e) {
      if (attempt !== this.attempt || this.lifetime.destroyed) return;
      if (e instanceof HttpErrorResponse && e.status === 401) return this.toSignIn();
      this.failed.set(true);
    } finally {
      if (attempt === this.attempt) clearTimeout(this.timer);
    }
  }
}
