import { Location } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  DestroyRef,
  DOCUMENT,
  ElementRef,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { Meta } from '@angular/platform-browser';
import { ActivatedRoute } from '@angular/router';
import { ACCOUNTS } from '@oggio/api';
import { Alert, Button, Link, WelcomeScreen } from '@oggio/components';
import { attempt, leaveForGoogle } from '../auth/google-trip';

type State = 'loading' | 'sign-in' | 'ready' | 'done' | 'expired';

/** Holds the link across the trip to Google, in this tab only and no longer than the attempt. */
const kept = 'oggio.export-link';

/** L2-214: the page the export email links to. Opening it uses nothing. */
@Component({
  imports: [Alert, Button, Link, WelcomeScreen],
  selector: 'og-export-download',
  host: { class: 'og-ui' },
  templateUrl: './export-download.html',
  styles: '.export__google { display: flex; gap: var(--space-2); align-items: center; }',
})
export class ExportDownload {
  private readonly accounts = inject(ACCOUNTS);
  private readonly document = inject(DOCUMENT);
  private readonly lifetime = inject(DestroyRef);
  private readonly screen = viewChild<unknown, ElementRef<HTMLElement>>(WelcomeScreen, {
    read: ElementRef,
  });
  private readonly link: string;
  private readonly size = signal<number | undefined>(undefined);

  protected readonly state = signal<State>('loading');
  protected readonly busy = signal(false);
  protected readonly failed = signal(false);

  protected readonly heading = computed(
    () =>
      ({
        loading: 'Checking your link…',
        'sign-in': 'Sign in to download',
        ready: 'Your data is ready',
        done: 'Your data is ready',
        expired: 'This link has expired',
      })[this.state()],
  );
  protected readonly lead = computed(() => {
    switch (this.state()) {
      case 'sign-in':
        return 'For your safety, your file only downloads when you’re signed in to Oggio as the account it belongs to.';
      case 'ready': {
        const size = this.size();
        return `One file${size === undefined ? '' : ', ' + readable(size)}. The link works once.`;
      }
      case 'done':
        return 'Your file is downloading. The link has now been used.';
      case 'expired':
        return 'Links to your data work once, for 7 days. Open My Account to ask for a new file.';
      default:
        return '';
    }
  });

  constructor() {
    const fragment = inject(ActivatedRoute).snapshot.fragment ?? '';
    this.link = new URLSearchParams(fragment).get('t') ?? this.remembered();
    this.forget();
    // The token leaves the address bar and the history at once.
    inject(Location).replaceState('/account/export');
    const meta = inject(Meta);
    const robots = meta.addTag({ name: 'robots', content: 'noindex' });
    this.lifetime.onDestroy(() => robots?.remove());
    void this.open();
    // The button goes away, so the outcome takes the focus.
    effect(() => {
      if (this.state() !== 'done' && this.state() !== 'expired') return;
      queueMicrotask(() => this.screen()?.nativeElement.querySelector<HTMLElement>('h1')?.focus());
    });
  }

  protected async signIn() {
    if (this.busy()) return;
    this.busy.set(true);
    this.failed.set(false);
    try {
      const google = await this.accounts.start('sign-in', '/account/export');
      this.remember();
      leaveForGoogle();
      this.document.defaultView?.location.assign(google);
    } catch {
      this.failed.set(true);
      this.busy.set(false);
    }
  }

  protected async download() {
    if (this.busy()) return;
    this.busy.set(true);
    this.failed.set(false);
    try {
      const { file, name } = await this.accounts.downloadExport(this.link);
      const address = URL.createObjectURL(file);
      const anchor = this.document.createElement('a');
      anchor.href = address;
      anchor.download = name;
      anchor.click();
      setTimeout(() => URL.revokeObjectURL(address), 1000);
      this.state.set('done');
    } catch (e) {
      const status = e instanceof HttpErrorResponse ? e.status : 0;
      if (status === 404) this.state.set('expired');
      else if (status === 401) this.toSignIn();
      else this.failed.set(true);
    } finally {
      this.busy.set(false);
    }
  }

  private async open() {
    try {
      const account = await this.accounts.identify();
      if (!account) return this.link ? this.toSignIn() : this.state.set('expired');
    } catch {
      return this.toSignIn();
    }
    if (!this.link) return this.state.set('expired');
    // A link that is not this account's says nothing until the button is pressed (L2-214).
    const size = await this.accounts.exportSize(this.link).catch(() => undefined);
    if (this.lifetime.destroyed) return;
    this.size.set(size);
    this.state.set('ready');
  }

  private toSignIn() {
    this.accounts.invalidate();
    this.remember();
    this.state.set('sign-in');
  }

  private remember() {
    try {
      sessionStorage.setItem(kept, JSON.stringify({ link: this.link, at: Date.now() }));
    } catch {
      // Without storage the visitor opens the email's link again after signing in.
    }
  }

  private remembered() {
    try {
      const saved = JSON.parse(sessionStorage.getItem(kept) ?? 'null');
      return saved && Date.now() - saved.at < attempt ? String(saved.link) : '';
    } catch {
      return '';
    }
  }

  private forget() {
    try {
      sessionStorage.removeItem(kept);
    } catch {
      // Nothing was kept.
    }
  }
}

function readable(bytes: number) {
  return bytes < 1_048_576
    ? `${Math.max(1, Math.round(bytes / 1024))} KB`
    : `${(bytes / 1_048_576).toFixed(1)} MB`;
}
