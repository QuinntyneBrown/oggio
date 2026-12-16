import { InjectionToken, type Signal } from '@angular/core';

/** L2-176: who is signed in on this browser. Everything here comes from Google. */
export interface Account {
  name: string;
  email: string;
  pictureUrl: string | null;
  /** ISO-8601 time of the first sign-up. */
  createdAt: string;
}

/** What the sign-in page needs before Google is involved. */
export interface SignInState {
  /** False while no Google client is set, so sign-in is switched off (L2-158). */
  configured: boolean;
  /** The email Google verified for a sign-in that found no account (L2-157). */
  pendingEmail: string | null;
}

export type SignInMode = 'sign-up' | 'sign-in';

/** Optional family accounts (L1-028). A household never needs one. */
export interface Accounts {
  /** `undefined` until it is known, `null` for a browser that is not signed in. */
  readonly account: Signal<Account | null | undefined>;
  /**
   * Who is signed in, read at most once per page load (L2-180). A browser that never signed in
   * asks nothing. `again` repeats the read after a failure.
   */
  identify(again?: boolean): Promise<Account | null>;
  signInState(): Promise<SignInState>;
  /** Starts one attempt and returns Google's address for it (L2-161). It fails after 15 seconds. */
  start(mode: SignInMode, returnTo?: string | null, another?: boolean): Promise<string>;
  /**
   * L2-157: makes the account from the identity Google already gave. Returns where to go next.
   * It fails after 15 seconds without an answer (L2-155).
   */
  accept(): Promise<string>;
  /**
   * L2-157: forgets the identity Google gave for a sign-in that found no account. It is sent as
   * the visitor leaves, so it outlives the page and waits for no answer.
   */
  discard(): void;
  /** L2-171: ends this browser's session. It fails after ten seconds without an answer. */
  signOut(): Promise<void>;
}

export const ACCOUNTS = new InjectionToken<Accounts>('Accounts');
