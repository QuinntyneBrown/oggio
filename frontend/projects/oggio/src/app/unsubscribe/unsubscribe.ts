import { Component, computed, effect, inject, signal, viewChild, ElementRef } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { ACCOUNTS, type StopDetails } from '@oggio/api';
import { Alert, Button, Link, WelcomeScreen } from '@oggio/components';

const ACCOUNT_EMAILS =
  'If you have an Oggio account, your morning email and Sunday look-ahead stay as they are in My Account.';

type State = 'loading' | 'ask' | 'done' | 'expired';

/** L2-192, L2-290: the page an email links to. It needs no sign-in and changes nothing until asked. */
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
  private readonly details = signal<StopDetails>({ kind: 'morning', email: '' });
  /** Share emails go to people who may have no account. */
  protected readonly shared = computed(() => this.details().kind.startsWith('share'));

  protected readonly heading = computed(() => {
    const state = this.state();
    if (state === 'done')
      return this.shared() ? 'You won’t get these any more' : 'You’re unsubscribed';
    if (state === 'expired') return 'This link has expired';
    if (state === 'loading') return 'Checking your link…';
    const details = this.details();
    switch (details.kind) {
      case 'share':
        return `Stop emails from ${details.name}?`;
      case 'share-all':
        return 'Stop all Oggio emails?';
      case 'morning':
        return 'Stop the morning email?';
      default:
        return 'Stop the Sunday look-ahead?';
    }
  });
  protected readonly lead = computed(() => {
    const state = this.state();
    if (state === 'expired') return 'Sign in to change your emails in My Account.';
    const details = this.details();
    if (details.kind === 'share') {
      if (state === 'ask')
        return `${details.name} won’t be able to share events with you by email. Other families still can.`;
      return state === 'done' ? `${details.name} can’t share events with this address.` : '';
    }
    if (details.kind === 'share-all') {
      if (state === 'ask')
        return `Nobody will be able to share events with you by email. ${ACCOUNT_EMAILS}`;
      return state === 'done' ? `Nobody can share events with this address. ${ACCOUNT_EMAILS}` : '';
    }
    const { kind, email } = details;
    const morning = kind === 'morning';
    switch (state) {
      case 'ask':
        return `We’ll stop sending ${morning ? 'today’s pick' : 'the week’s best bets'} to ${email}. You can turn it back on any time in My Account.`;
      case 'done':
        return `No more ${morning ? 'morning emails' : 'Sunday look-aheads'} to ${email}. You can turn them back on any time in My Account.`;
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
