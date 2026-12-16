import { DOCUMENT, Service, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom, timeout } from 'rxjs';
import type { Account, Accounts, SignInMode, SignInState } from './accounts';

/** Set with the session. It holds no secret: it only says that asking who is signed in is worthwhile. */
const hint = '__Host-oggio-account';
/** L2-155: starting or finishing a sign-in never waits longer than this. */
const patience = 15_000;

@Service()
export class AccountsClient implements Accounts {
  private readonly http = inject(HttpClient);
  private readonly document = inject(DOCUMENT);
  private readonly current = signal<Account | null | undefined>(undefined);
  private reading?: Promise<Account | null>;
  readonly account = this.current.asReadonly();

  identify(again = false) {
    if (again) this.reading = undefined;
    return (this.reading ??= this.read());
  }

  signInState() {
    return firstValueFrom(this.http.get<SignInState>('/api/auth/state'));
  }

  async start(mode: SignInMode, returnTo?: string | null, pendingVersion?: string) {
    const body = { mode, returnTo: returnTo ?? null, another: !!pendingVersion, pendingVersion };
    const attempt = this.http.post<{ url: string }>('/api/auth/google/start', body);
    return (await firstValueFrom(attempt.pipe(timeout(patience)))).url;
  }

  async accept(pendingVersion: string) {
    const { next } = await firstValueFrom(
      this.http
        .post<{ next: string }>('/api/auth/pending/accept', { pendingVersion })
        .pipe(timeout(patience)),
    );
    // The server has just signed this browser in.
    this.reading = undefined;
    return next;
  }

  discard(pendingVersion: string) {
    // A beacon is delivered even when the page is on its way out.
    const body = new Blob([JSON.stringify({ pendingVersion })], { type: 'application/json' });
    this.document.defaultView?.navigator.sendBeacon('/api/auth/pending/discard', body);
  }

  async signOut() {
    try {
      await firstValueFrom(this.http.post<void>('/api/auth/sign-out', null).pipe(timeout(10_000)));
    } catch (e) {
      // A session that had already ended is signed out all the same (L2-171).
      if (!(e instanceof HttpErrorResponse && e.status === 401)) throw e;
    }
    this.forget();
  }

  private async read() {
    // L2-180: an anonymous household never asks who is signed in.
    if (!this.document.cookie.split('; ').includes(hint + '=1')) {
      this.current.set(null);
      return null;
    }
    try {
      const account = await firstValueFrom(this.http.get<Account>('/api/account'));
      this.current.set(account);
      return account;
    } catch (e) {
      if (!(e instanceof HttpErrorResponse && e.status === 401)) {
        this.reading = undefined;
        throw e;
      }
      // L2-174: a session that ended is an anonymous browser, with no error.
      this.forget();
      return null;
    }
  }

  /** L2-172: nothing of the account stays in the page once it is signed out. */
  private forget() {
    this.current.set(null);
    this.reading = Promise.resolve(null);
    this.document.cookie = hint + '=; Max-Age=0; Path=/; Secure; SameSite=Lax';
  }
}
