import { Component, computed, effect, inject, signal, viewChild, ElementRef } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { ACCOUNTS } from '@oggio/api';
import { Alert, Button, Link, WelcomeScreen } from '@oggio/components';

type State = 'loading' | 'ask' | 'done' | 'expired';

/** L2-192: the page an email links to. It needs no sign-in and changes nothing until asked. */
@Component({
  imports: [Alert, Button, Link, WelcomeScreen],
  selector: 'og-unsubscribe',
  host: { class: 'og-ui' },
  templateUrl: './unsubscribe.html',
})
export class Unsubscribe {
  private readonly accounts = inject(ACCOUNTS);
  private readonly link = inject(ActivatedRoute).snapshot.queryParamMap.get('t') ?? '';
  private readonly screen = viewChild<unknown, ElementRef<HTMLElement>>(WelcomeScreen, {
    read: ElementRef,
  });

  protected readonly state = signal<State>('loading');
  protected readonly busy = signal(false);
  protected readonly failed = signal(false);
  private readonly details = signal({ kind: 'morning' as 'morning' | 'sunday', email: '' });

  protected readonly heading = computed(() => {
    const state = this.state();
    if (state === 'done') return 'You’re unsubscribed';
    if (state === 'expired') return 'This link has expired';
    if (state === 'loading') return 'Checking your link…';
    return this.details().kind === 'morning'
      ? 'Stop the morning email?'
      : 'Stop the Sunday look-ahead?';
  });
  protected readonly lead = computed(() => {
    const { kind, email } = this.details();
    const morning = kind === 'morning';
    switch (this.state()) {
      case 'ask':
        return `We’ll stop sending ${morning ? 'today’s pick' : 'the week’s best bets'} to ${email}. You can turn it back on any time in My Account.`;
      case 'done':
        return `No more ${morning ? 'morning emails' : 'Sunday look-aheads'} to ${email}. You can turn them back on any time in My Account.`;
      case 'expired':
        return 'Sign in to change your emails in My Account.';
      default:
        return '';
    }
  });

  constructor() {
    void this.accounts.unsubscribeDetails(this.link).then(
      (details) => {
        this.details.set(details);
        this.state.set('ask');
      },
      () => this.state.set('expired'),
    );
    // The button goes away, so the outcome takes the focus.
    effect(() => {
      if (this.state() !== 'done') return;
      queueMicrotask(() => this.screen()?.nativeElement.querySelector<HTMLElement>('h1')?.focus());
    });
  }

  protected async stop() {
    if (this.busy()) return;
    this.busy.set(true);
    this.failed.set(false);
    try {
      await this.accounts.unsubscribe(this.link);
      this.state.set('done');
    } catch {
      this.failed.set(true);
    } finally {
      this.busy.set(false);
    }
  }
}
