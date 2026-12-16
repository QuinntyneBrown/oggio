import { DOCUMENT, DestroyRef, Service, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { EMPTY, firstValueFrom, fromEvent, timeout } from 'rxjs';
import type {
  Account,
  Accounts,
  Delivery,
  DeviceSession,
  Preferences,
  SignInMode,
  SignInState,
} from './accounts';
import { dropPushSubscription } from './push-device';
import { clearAccountData } from './account-storage';

/** Set with the session. It holds no secret: it only says that asking who is signed in is worthwhile. */
const hint = '__Host-oggio-account';
/** L2-155: starting or finishing a sign-in never waits longer than this. */
const patience = 15_000;

type Early = {
  sessions?: Promise<DeviceSession[]>;
  preferences?: Promise<Preferences>;
  delivery?: Promise<Delivery>;
};

@Service()
export class AccountsClient implements Accounts {
  private readonly http = inject(HttpClient);
  private early: Early = {};
  /** The profile holds an export state the server may since have changed. */
  private stale = false;
  private readonly document = inject(DOCUMENT);
  private readonly channel = this.document.defaultView?.BroadcastChannel
    ? new BroadcastChannel('oggio-account')
    : undefined;
  readonly sessionChanges = this.channel ? fromEvent(this.channel, 'message') : EMPTY;
  private readonly current = signal<Account | null | undefined>(undefined);
  private reading?: Promise<Account | null>;
  private failed = false;
  private generation = 0;
  readonly account = this.current.asReadonly();

  constructor() {
    // sessionStorage is private to a tab, so each open window clears its own old profile.
    this.channel?.addEventListener('message', () => {
      void clearAccountData(this.document.defaultView, this.current()?.pictureUrl);
    });
    inject(DestroyRef).onDestroy(() => this.channel?.close());
  }

  identify(again = false) {
    // A different tab can change the sign-in hint even when our own page has not navigated.
    if (!this.hinted()) {
      if (this.current() !== null) this.invalidate();
      this.current.set(null);
      return (this.reading ??= Promise.resolve(null));
    }
    if (again || this.current() === null) this.invalidate();
    return (this.reading ??= this.read(this.generation));
  }

  clearFailedRead() {
    if (this.failed) this.invalidate();
  }

  invalidate() {
    this.early = {};
    this.generation++;
    this.failed = false;
    this.reading = undefined;
    this.current.set(undefined);
  }

  private hinted() {
    return this.document.cookie.split('; ').includes(hint + '=1');
  }

  announceSignIn() {
    if (this.hinted()) this.channel?.postMessage(null);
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
    this.invalidate();
    this.announceSignIn();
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
    const cleanup = this.forget();
    // No account details leave this window. Another session may already own the cookie.
    this.channel?.postMessage(null);
    await cleanup;
  }

  preferences() {
    return this.take('preferences') ?? this.readPreferences();
  }

  private readPreferences() {
    return firstValueFrom(
      this.http.get<Preferences>('/api/account/preferences').pipe(timeout(10_000)),
    );
  }

  delivery() {
    return this.take('delivery') ?? this.readDelivery();
  }

  private readDelivery() {
    return firstValueFrom(this.http.get<Delivery>('/api/account/delivery').pipe(timeout(10_000)));
  }

  /** L2-196, L2-209: My Account's reads start with the account read, not after it. */
  prefetch() {
    if (!this.hinted()) return;
    // L2-211: the next visit asks the server what became of the request.
    if (this.stale) {
      this.stale = false;
      this.invalidate();
    }
    const early = <T>(read: Promise<T>) => {
      void read.catch(() => undefined); // The page that asks for it reports a failure.
      return read;
    };
    this.early = {
      sessions: early(this.readSessions()),
      preferences: early(this.readPreferences()),
      delivery: early(this.readDelivery()),
    };
  }

  /** An early read answers once; every later one asks the server again. */
  private take<K extends keyof Early>(key: K): Early[K] | undefined {
    const read = this.early[key];
    delete this.early[key];
    return read;
  }

  sessions() {
    return this.take('sessions') ?? this.readSessions();
  }

  private async readSessions() {
    const list = await firstValueFrom(
      this.http.get<{ sessions: DeviceSession[] }>('/api/account/sessions').pipe(timeout(10_000)),
    );
    return list.sessions;
  }

  async revokeOthers() {
    const answer = await firstValueFrom(
      this.http
        .post<{ sessions: DeviceSession[] }>('/api/account/sessions/revoke-others', null)
        .pipe(timeout(10_000)),
    );
    return answer.sessions;
  }

  async deleteAccount(key: string) {
    await firstValueFrom(
      this.http
        .delete<void>('/api/account', { headers: { 'Idempotency-Key': key } })
        .pipe(timeout(10_000)),
    );
    const cleanup = this.forget();
    // Other windows of this browser are signed out too. No account detail is sent.
    this.channel?.postMessage(null);
    await cleanup;
  }

  async requestExport() {
    const answer = await firstValueFrom(
      this.http
        .post<{
          status: string;
          requestedAt: string;
          alreadyPending?: boolean;
        }>('/api/account/export', null)
        .pipe(timeout(10_000)),
    );
    const account = this.current();
    if (account) {
      const sent = answer.status !== 'pending';
      this.current.set({
        ...account,
        export: sent
          ? { status: 'none', requestedAt: null }
          : { status: 'pending', requestedAt: answer.requestedAt },
      });
      this.stale = true;
    }
    return !!answer.alreadyPending;
  }

  async exportSize(link: string) {
    const answer = await firstValueFrom(
      this.http
        .post<{ size: number }>('/api/account/export/details', { token: link })
        .pipe(timeout(10_000)),
    );
    return answer.size;
  }

  async downloadExport(link: string) {
    const answer = await firstValueFrom(
      this.http
        .post(
          '/api/account/export/download',
          { token: link },
          { observe: 'response', responseType: 'blob' },
        )
        .pipe(timeout(60_000)),
    );
    const named = /filename="?([^";]+)/.exec(answer.headers.get('content-disposition') ?? '');
    return { file: answer.body!, name: named?.[1] ?? 'oggio-data.json' };
  }

  async savePush(subscription: PushSubscriptionJSON) {
    const { endpoint, keys } = subscription;
    await firstValueFrom(
      this.http
        .put<void>('/api/account/push-subscription', {
          endpoint,
          keys: { p256dh: keys?.['p256dh'], auth: keys?.['auth'] },
        })
        .pipe(timeout(10_000)),
    );
  }

  async deletePush(endpoint: string) {
    await firstValueFrom(
      this.http
        .delete<void>('/api/account/push-subscription', { body: { endpoint } })
        .pipe(timeout(10_000)),
    );
  }

  async savePreferences(change: Partial<Preferences>) {
    await firstValueFrom(
      this.http.patch<void>('/api/account/preferences', change).pipe(timeout(10_000)),
    );
  }

  unsubscribeDetails(link: string) {
    return firstValueFrom(
      this.http
        .get<{ kind: 'morning' | 'sunday'; email: string }>('/api/unsubscribe', {
          params: { t: link },
        })
        .pipe(timeout(10_000)),
    );
  }

  async unsubscribe(link: string) {
    await firstValueFrom(
      this.http.post<void>('/unsubscribe', null, { params: { t: link } }).pipe(timeout(10_000)),
    );
  }

  private async read(generation: number) {
    try {
      const account = await firstValueFrom(this.http.get<Account>('/api/account'));
      if (generation !== this.generation) return this.current() ?? null;
      if (!this.hinted()) {
        this.current.set(null);
        return null;
      }
      this.current.set(account);
      return account;
    } catch (e) {
      // The old page's 401 must never clear a newer browser session.
      if (generation !== this.generation) return this.current() ?? null;
      if (!(e instanceof HttpErrorResponse && e.status === 401)) {
        // The guard, page and shell share this failure until retry or the next navigation.
        this.failed = true;
        throw e;
      }
      // L2-174: a session that ended is an anonymous browser, with no error.
      await this.forget();
      return null;
    }
  }

  /** L2-172: nothing of the account stays in the page once it is signed out. */
  private forget() {
    const photo = this.current()?.pictureUrl;
    this.invalidate();
    this.current.set(null);
    this.reading = Promise.resolve(null);
    this.document.cookie = hint + '=; Max-Age=0; Path=/; Secure; SameSite=Lax';
    void dropPushSubscription(this.document.defaultView);
    return clearAccountData(this.document.defaultView, photo);
  }
}
