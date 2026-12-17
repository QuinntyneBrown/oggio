import { InjectionToken, type Signal } from '@angular/core';
import type { Observable } from 'rxjs';

/** L2-176: who is signed in on this browser. Everything here comes from Google. */
export interface Account {
  name: string;
  email: string;
  pictureUrl: string | null;
  /** ISO-8601 time of the first sign-up. */
  createdAt: string;
  /** Present only while a file can be asked for (L2-213). */
  export?: DataExport;
}

export interface DataExport {
  status: 'none' | 'pending' | 'failed';
  requestedAt: string | null;
}

/** What the sign-in page needs before Google is involved. */
export interface SignInState {
  /** False while no Google client is set, so sign-in is switched off (L2-158). */
  configured: boolean;
  /** The email Google verified for a sign-in that found no account (L2-157). */
  pendingEmail: string | null;
  /** Remaining lifetime of that choice, measured by the server (L2-157). */
  pendingExpiresInMs: number | null;
  /** Opaque version of this tab's choice. Never persisted or added to a URL. */
  pendingVersion: string | null;
}

/** L2-187: the emails a signed-in family chose. */
export interface Preferences {
  emailPick: boolean;
  /** The local time of the morning email, as HH:mm. */
  emailTime: string;
  weeklyLookAhead: boolean;
}

/** What this deployment can deliver. Nothing it cannot is offered. */
export interface Delivery {
  email: boolean;
  /** The server's public key for Web Push, or null while push is not delivered. */
  pushKey: string | null;
}

/** L2-201: one browser that is signed in to the account. */
export interface DeviceSession {
  name: string;
  kind: 'computer' | 'phone';
  place: string | null;
  lastActiveAt: string;
  current: boolean;
}

export type SignInMode = 'sign-up' | 'sign-in';

/** Optional family accounts (L1-028). A household never needs one. */
export interface Accounts {
  /** `undefined` until it is known, `null` for a browser that is not signed in. */
  readonly account: Signal<Account | null | undefined>;
  /** A sibling window signed in or out. Check the current session before showing a profile. */
  readonly sessionChanges: Observable<unknown>;
  /** A successful Google return or acceptance can change the session in other windows. */
  announceSignIn(): void;
  /**
   * Who is signed in, read at most once per page load (L2-180). A browser that never signed in
   * asks nothing. `again` repeats the read after a failure.
   */
  identify(again?: boolean): Promise<Account | null>;
  /** Starts My Account's reads beside the account read. */
  prefetch(): void;
  /** Allow the next page to try again after a temporary failure. */
  clearFailedRead(): void;
  /** Retire the profile and any outstanding read before a browser page can be restored. */
  invalidate(): void;
  signInState(): Promise<SignInState>;
  /** Start one attempt. A version asks Google to choose another account for that choice only. */
  start(mode: SignInMode, returnTo?: string | null, pendingVersion?: string): Promise<string>;
  /**
   * L2-157: makes the account from the identity Google already gave. Returns where to go next.
   * It fails after 15 seconds without an answer (L2-155).
   */
  accept(pendingVersion: string): Promise<string>;
  /**
   * L2-157: forgets the identity Google gave for a sign-in that found no account. It is sent as
   * the visitor leaves, so it outlives the page and waits for no answer.
   */
  discard(pendingVersion: string): void;
  /** L2-171: ends this browser's session. It fails after ten seconds without an answer. */
  signOut(): Promise<void>;
  /**
   * Closes the account and its household, then forgets it in this browser (L2-217). The same key
   * makes a retry safe. It fails after ten seconds without an answer.
   */
  deleteAccount(key: string): Promise<void>;
  /** Asks for the account's data. True when one was already on its way (L2-211). */
  requestExport(): Promise<boolean>;
  /** The size of the signed-in account's own file behind a link. Asking uses nothing (L2-214). */
  exportSize(link: string): Promise<number>;
  /** The file behind a link, which is then used up. */
  downloadExport(link: string): Promise<{ file: Blob; name: string }>;
  preferences(): Promise<Preferences>;
  delivery(): Promise<Delivery>;
  /** Where the account is signed in, this browser first. */
  sessions(): Promise<DeviceSession[]>;
  /** Ends every other session of the account and answers with what is left. */
  revokeOthers(): Promise<DeviceSession[]>;
  /** Stores or refreshes this browser's subscription for the account (L2-188). */
  savePush(subscription: PushSubscriptionJSON): Promise<void>;
  deletePush(endpoint: string): Promise<void>;
  /** Saves only what it names. It fails after ten seconds without an answer (L2-187). */
  savePreferences(change: Partial<Preferences>): Promise<void>;
  /** What a signed link would stop (L2-192, L2-290). */
  unsubscribeDetails(link: string): Promise<StopDetails>;
  /** Stops just that. The link alone is the authority. */
  unsubscribe(link: string): Promise<void>;
}

/**
 * The account's own emails name the address they go to. A share email's link names its sender, or nobody when it
 * stops every sender, and never the address. A collection's link names the collection, with its address while it is
 * published.
 */
export type StopDetails =
  | { kind: 'morning' | 'sunday'; email: string }
  | { kind: 'share'; name: string }
  | { kind: 'share-all' }
  | { kind: 'collection'; name: string; slug: string | null };

export const ACCOUNTS = new InjectionToken<Accounts>('Accounts');
