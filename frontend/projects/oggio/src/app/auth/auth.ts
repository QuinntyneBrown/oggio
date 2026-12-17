import {
  IMAGE_LOADER,
  type ImageLoaderConfig,
  NgOptimizedImage,
  NgTemplateOutlet,
} from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  DestroyRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  linkedSignal,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ACCOUNTS, FAMILY, readHomePick, returnAddress, type SignInMode } from '@oggio/api';
import { Alert, BrandMark, Button, Header, Icon, PageHeading, SkipLink } from '@oggio/components';
import { attempt, backFromGoogle, leaveForGoogle } from './google-trip';

type Problem = 'cancelled' | 'error' | 'failing' | 'limited' | 'unconfigured';

const messages: Record<Problem, string> = {
  cancelled: 'The Google window closed before you finished. Try again when you’re ready.',
  error: 'Google sign-in didn’t finish. Please try again.',
  failing: 'Couldn’t sign you in right now. Please try again in a moment.',
  limited: 'Too many tries. Wait a minute, then try again.',
  unconfigured: 'Google sign-in isn’t available yet. You can keep using Oggio without an account.',
};

/** L2-152: sign-up and sign-in share one page and differ in their words. Accounts stay optional. */
@Component({
  providers: [
    {
      provide: IMAGE_LOADER,
      useValue: ({ src, width }: ImageLoaderConfig) => {
        if (!width) return src;
        const photo = src.startsWith('/images/') ? '/api/home-pick/photo/original' : src;
        // The fixed frame is two rem shorter than the viewport. Round to a bounded cache size.
        const height = Math.round(((innerHeight - 32) * devicePixelRatio) / 200) * 200;
        return photo + '?width=' + width + '&height=' + Math.min(1600, Math.max(200, height));
      },
    },
  ],
  imports: [
    Alert,
    BrandMark,
    Button,
    Header,
    Icon,
    NgOptimizedImage,
    NgTemplateOutlet,
    PageHeading,
    RouterLink,
    SkipLink,
  ],
  host: {
    class: 'og-ui',
    '(window:pagehide)': 'forget()',
    '(window:pageshow)': 'returned($event)',
  },
  selector: 'og-auth',
  styleUrl: './auth.scss',
  templateUrl: './auth.html',
})
export class AuthPage {
  private readonly accounts = inject(ACCOUNTS);
  private readonly family = inject(FAMILY);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly injector = inject(Injector);
  private readonly lifetime = inject(DestroyRef);
  private readonly button = viewChild<Button>('button');
  private readonly data = toSignal(this.route.data, { requireSync: true });
  private readonly query = toSignal(this.route.queryParamMap, { requireSync: true });
  /** Switching modes replaces this history entry. Keep whether Back has an app page to return to. */
  protected readonly fromApp: boolean =
    this.router.currentNavigation()?.extras.state?.['fromApp'] ??
    !!this.router.currentNavigation()?.previousNavigation;

  protected readonly mode = computed(() => this.data()['mode'] as SignInMode);
  protected readonly signUp = computed(() => this.mode() === 'sign-up');
  protected readonly returnTo = computed(() => returnAddress(this.query().get('return')));
  /** The other mode keeps the return address and drops any message (L2-152). */
  protected readonly other = computed(() => (this.returnTo() ? { return: this.returnTo() } : {}));
  // Wait for the published pick so a wide screen never downloads two different photos.
  protected readonly pick = toSignal(readHomePick());
  /** From LG the page shows the pick Welcome features. Below that its photo is never requested. */
  private readonly large = globalThis.matchMedia?.('(min-width: 62rem)');
  protected readonly wide = signal(!!this.large?.matches);
  protected readonly place = computed(() => this.pick()?.location.split(', ').at(-1));
  protected readonly venue = computed(() => this.pick()?.location.split(', ')[0]);

  protected readonly configured = signal(true);
  /** The email Google verified for a sign-in with no account, while the visitor decides (L2-157). */
  protected readonly email = signal<string | null>(null);
  protected readonly busy = signal<'google' | 'finishing' | null>(null);
  protected readonly problem = linkedSignal<Problem | null>(() => {
    const state = this.query().get('state');
    return state === 'cancelled' || state === 'error' || state === 'failing' || state === 'limited'
      ? state
      : null;
  });
  protected readonly message = computed(() => {
    const problem = this.configured() ? this.problem() : 'unconfigured';
    return problem ? messages[problem] : '';
  });
  protected readonly noAccount = computed(() => !this.signUp() && !!this.email());
  // The server may already be holding an identity even before the first response arrives.
  private choice = !this.signUp() && this.query().get('state') === 'no-account';
  private pendingVersion?: string;
  private discardWhenRead = false;
  private expiry?: ReturnType<typeof setTimeout>;

  constructor() {
    const resize = (e: MediaQueryListEvent) => this.wide.set(e.matches);
    this.large?.addEventListener('change', resize);
    this.lifetime.onDestroy(() => {
      this.large?.removeEventListener('change', resize);
      clearTimeout(this.expiry);
      this.forget();
    });
    void this.read();
    // L2-155: Back from Google with no answer loads this page again. That is a cancelled try.
    if (this.leftForGoogle() && !this.problem()) this.problem.set('cancelled');
    // L2-156: back from Google with a message, the button has the focus it had on leaving.
    if (this.problem()) this.refocus();
  }

  /** Starts one attempt and leaves for Google by redirect, never a popup (L2-161). */
  protected async signIn(another = false) {
    if (this.busy() || (another && !this.pendingVersion)) return;
    this.busy.set('google');
    this.problem.set(null);
    try {
      const google = await this.accounts.start(
        this.mode(),
        this.returnTo(),
        another ? this.pendingVersion : undefined,
      );
      // A mode switch, Back or a restored page may have ended this attempt during the wait.
      if (this.lifetime.destroyed || this.busy() !== 'google') return;
      if (another) this.clearChoice();
      // L2-155: this entry of the history remembers the trip, so Back from Google can say so.
      history.replaceState({ ...history.state, leftForGoogle: Date.now() }, '');
      // L2-175: the page Google sends the visitor to can tell that it is an arrival, not a reload.
      leaveForGoogle();
      location.assign(google);
    } catch (e) {
      if (!this.lifetime.destroyed && this.busy() === 'google') this.fail(e);
    }
  }

  /** "Sign up with {email}" makes the account from what Google already gave (L2-157). */
  protected async accept() {
    if (this.busy() || !this.pendingVersion) return;
    this.busy.set('finishing');
    this.problem.set(null);
    try {
      const next = await this.accounts.accept(this.pendingVersion);
      this.family.invalidate();
      if (!this.lifetime.destroyed) await this.router.navigateByUrl(next, { replaceUrl: true });
    } catch {
      if (this.lifetime.destroyed) return;
      // The held identity ran out or the wait passed 15 seconds, so the visitor starts again
      // from the usual page.
      this.clearChoice();
      this.problem.set('error');
      this.busy.set(null);
      this.refocus();
    }
  }

  /** L2-152: Back and the wordmark return to where the visitor came from, or to Welcome. */
  protected back(event?: Event) {
    event?.preventDefault();
    this.forget();
    if (this.fromApp) history.back();
    else void this.router.navigateByUrl('/');
  }

  /** L2-155: a page the browser kept while Google was open comes back still waiting. */
  protected returned(event: PageTransitionEvent) {
    if (!event.persisted || this.busy() !== 'google') return;
    backFromGoogle();
    this.leftForGoogle();
    this.busy.set(null);
    this.problem.set('cancelled');
    this.refocus();
  }

  /**
   * L2-157: a choice left unmade discards the identity Google gave, so no account can come of it.
   * Leaving means Back, the wordmark, the browser's own Back, another address or closing the tab.
   */
  protected forget() {
    // A busy page has made its choice: it is on its way to Google or finishing a sign-up.
    if (!this.choice || this.busy()) return;
    if (this.pendingVersion) this.accounts.discard(this.pendingVersion);
    else this.discardWhenRead = true;
    this.clearChoice();
  }

  private clearChoice() {
    this.choice = false;
    this.pendingVersion = undefined;
    clearTimeout(this.expiry);
    this.email.set(null);
  }

  /** Whether this entry of the history left for Google while an attempt could still be open. Asked once. */
  private leftForGoogle() {
    const { leftForGoogle, ...rest } = (history.state ?? {}) as { leftForGoogle?: number };
    if (!leftForGoogle) return false;
    history.replaceState(rest, '');
    return Date.now() - leftForGoogle < attempt;
  }

  private async read() {
    const requested = Date.now();
    try {
      const state = await this.accounts.signInState();
      const version =
        state.pendingEmail && /^[A-F0-9]{64}$/.test(state.pendingVersion ?? '')
          ? state.pendingVersion
          : null;
      // A late response to this tab's original request is the only safe way to discard it.
      // A cookie alone may now belong to a different tab's choice.
      if (this.discardWhenRead) {
        this.discardWhenRead = false;
        if (version) this.accounts.discard(version);
        return;
      }
      if (this.lifetime.destroyed) return;
      this.configured.set(state.configured);
      if (!this.choice) return;
      // Never restart the ten minutes on reload. Allow for time spent waiting for the answer.
      const remaining = Math.min(state.pendingExpiresInMs ?? 0, attempt) - (Date.now() - requested);
      if (!version || remaining <= 0 || (this.pendingVersion && this.pendingVersion !== version))
        return this.clearChoice();
      this.pendingVersion = version;
      this.email.set(state.pendingEmail);
      clearTimeout(this.expiry);
      this.expiry = setTimeout(() => {
        this.clearChoice();
        if (!this.busy()) this.refocus();
      }, remaining);
    } catch {
      if (!this.lifetime.destroyed) this.problem.set('failing');
    }
  }

  private fail(error: unknown) {
    const status = error instanceof HttpErrorResponse ? error.status : 0;
    // A 503 can also be temporary. Only the configuration can switch off the button.
    if (status === 503) void this.read();
    if (status === 410) this.clearChoice();
    this.problem.set(status === 410 ? 'error' : status === 429 ? 'limited' : 'failing');
    this.busy.set(null);
    this.refocus();
  }

  /** L2-155: the button keeps the focus through a wait and after it, once it is ready again. */
  private refocus() {
    afterNextRender(() => this.button()?.focus(), { injector: this.injector });
  }
}
