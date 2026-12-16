import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { ACCOUNTS, type DeviceSession } from '@oggio/api';
import { Alert, Button, Icon, Skeleton } from '@oggio/components';
import { lastActive } from './last-active';

interface Row extends DeviceSession {
  when: string;
}

/** L2-197 and L2-206: where this account is signed in, read on each visit and never polled. */
@Component({
  selector: 'og-devices',
  imports: [Alert, Button, Icon, Skeleton],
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
      this.rows.set(sessions.map((s) => ({ ...s, when: lastActive(s.lastActiveAt, s.current) })));
    } catch (e) {
      if (attempt !== this.attempt || this.lifetime.destroyed) return;
      if (e instanceof HttpErrorResponse && e.status === 401) {
        this.accounts.invalidate();
        await this.router.navigate(['/sign-in'], {
          queryParams: { return: '/account' },
          replaceUrl: true,
        });
        return;
      }
      this.failed.set(true);
    } finally {
      if (attempt === this.attempt) clearTimeout(this.timer);
    }
  }
}
