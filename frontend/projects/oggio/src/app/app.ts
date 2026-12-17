import {
  Header,
  AppShell,
  Spinner,
  type NavigationItem,
  type ShellAccount,
} from '@oggio/components';
import {
  Component,
  computed,
  DOCUMENT,
  effect,
  inject,
  linkedSignal,
  signal,
  untracked,
} from '@angular/core';
import { Title } from '@angular/platform-browser';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationStart, Router, RouterOutlet } from '@angular/router';
import { product, ACCOUNTS, FAMILY, OutingsClient } from '@oggio/api';
import { keepTypingInView } from './keep-typing-in-view';
import { googleArrival } from './auth/google-trip';
import { EventReturn } from './event/event-return';
import { NotInterestedHost } from './not-interested/not-interested-host';

/** The pages that place the wordmark themselves. Setup shows it in its side panel from LG only. */
const brandedPages =
  /^\/($|(unavailable|explore|terms|privacy|account\/export|sign-in|sign-up|unsubscribe)$|(e|c|setup)\/)/;

@Component({
  imports: [RouterOutlet, AppShell, Header, NotInterestedHost, Spinner],
  selector: 'og-root',
  host: {
    '(document:visibilitychange)': 'resumeShell()',
    '(window:pageshow)': 'resumeShell()',
  },
  styleUrl: './app.scss',

  templateUrl: './app.html',
})
export class App {
  protected readonly api = inject(FAMILY);
  protected readonly todayDate = inject(OutingsClient).todayDate;
  private readonly router = inject(Router);
  /** Starts watching for a list left for an event's page (L2-300). */
  protected readonly eventReturn = inject(EventReturn);
  private readonly navigation = this.router.lastSuccessfulNavigation;
  protected readonly path = computed(
    () => this.navigation()?.finalUrl?.toString().split(/[?#]/)[0],
  );
  /** The wordmark stands alone only while the first page opens, or on a page with no shell (L2-075). */
  protected readonly branded = computed(() => brandedPages.test(this.path() ?? ''));
  /** An answer opened from Household keeps the app shell, with Household selected (#22). */
  private readonly editing = computed(() => !!this.path()?.startsWith('/household/edit/'));
  protected readonly tabs = computed(
    () =>
      (this.api.state()?.next === null || !!this.api.state()?.returnToHousehold) && this.appPage(),
  );
  /** L2-169: My Account sits in the shell and is not a tab, so none is current there. */
  private readonly appPage = computed(
    () => this.path() === '/account' || this.items().some((item) => item.current),
  );
  private readonly destinations: readonly NavigationItem[] = [
    { label: 'Today', href: '/today', icon: 'home' },
    { label: 'Ahead', href: '/ahead', icon: 'calendar' },
    { label: 'Plans', href: '/plans', icon: 'repeat' },
    { label: 'Household', href: '/household', icon: 'users' },
  ];
  protected readonly items = computed(() =>
    this.destinations.map((item) => ({
      ...item,
      current:
        this.path() === item.href ||
        (item.href === '/today' &&
          (!!this.path()?.startsWith('/today/') || !!this.path()?.startsWith('/e/'))) ||
        // L2-317: what is coming to theatres opens from Today and stays in the shell.
        (item.href === '/today' && this.path() === '/films') ||
        (item.href === '/today' && /^\/(today|share)\//.test(this.path() ?? '')) ||
        // L2-305: Personalisation opens from Household and stays in the shell.
        (item.href === '/household' && (this.editing() || this.path() === '/personalisation')),
    })),
  );
  private readonly accounts = inject(ACCOUNTS);
  private readonly document = inject(DOCUMENT);
  protected readonly openingAccount = this.document.location.pathname.split('/')[1] === 'account';
  /** L2-075: until a page arrives, the wordmark stands where that page puts it. */
  protected readonly place = computed(() => {
    const path = this.path() ?? this.document.location.pathname;
    if (['/explore', '/sign-in', '/sign-up'].includes(path)) return 'usual';
    // A signed-in family that opens the home page goes on to Today (L2-159).
    return path !== '/' || this.memberLoading() || this.member() ? 'shell' : 'welcome';
  });
  private refreshHousehold = false;

  /** Check the hint on return. A sibling session change also retires the previous household. */
  protected resumeShell() {
    if (this.document.visibilityState !== 'visible' || this.path() === '/account') return;
    void this.accounts.identify().catch(() => this.unknown.set(true));
    if (this.refreshHousehold) {
      this.refreshHousehold = false;
      void this.api.restore().catch(() => undefined);
    }
  }

  /**
   * The last read of who is signed in failed. There is no entry to show or to wait for, and its
   * place is kept so the bar does not move when a later read succeeds.
   */
  protected readonly unknown = signal(false);
  /** L2-173: the signed-in member behind the avatar. A household with no account has none. */
  protected readonly member = computed<ShellAccount | null>(() => {
    const account = this.accounts.account();
    if (!account) return null;
    return {
      name: account.name.trim() || account.email.split('@')[0],
      photo: account.pictureUrl,
    };
  });
  /** L2-174: a circle keeps the avatar's place while the account is read. */
  protected readonly memberLoading = computed(
    () => this.accounts.account() === undefined && !this.unknown(),
  );
  /**
   * L2-174: when a session ends, the avatar goes and nothing else moves. Its place stays empty
   * until the family leaves the shell.
   */
  protected readonly keepsPlace = linkedSignal<{ shell: boolean; member: boolean }, boolean>({
    // The route, not the tabs: a changed session re-reads the household, which hides them briefly.
    source: () => ({ shell: this.appPage(), member: !!this.member() }),
    computation: ({ shell, member }, previous) => shell && (member || !!previous?.value),
  });
  protected readonly householdLabel = computed(() => {
    const state = this.api.state();
    const name = state?.steps.find((step) => step.key === 'name')?.values?.[0];
    const household = name ? name + '’s household' : 'Your household';
    return state?.placeName ? household + '\u00a0· ' + state.placeName : household;
  });
  constructor() {
    inject(Title).setTitle(product);
    keepTypingInView();
    if (
      inject(googleArrival) &&
      !['/sign-in', '/sign-up'].includes(this.document.location.pathname)
    )
      this.accounts.announceSignIn();
    this.router.events.pipe(takeUntilDestroyed()).subscribe((event) => {
      if (event instanceof NavigationStart) this.accounts.clearFailedRead();
    });
    this.accounts.sessionChanges.pipe(takeUntilDestroyed()).subscribe(() => {
      // My Account handles its own redirect. Elsewhere the shell can stay on the current page.
      if (this.path() === '/account') return;
      this.accounts.invalidate();
      this.refreshHousehold ||= !!this.api.state() || this.api.restoring;
      this.api.invalidate();
      // A different window cannot decide a pending Google choice for this tab.
      if (this.path() === '/sign-in' || this.path() === '/sign-up') return;
      this.resumeShell();
    });
    // L2-180: one read per page load, and none for a browser that never signed in. Asking again
    // after each navigation costs nothing, and picks up a sign-in that happened without a reload.
    effect(() => {
      this.navigation();
      untracked(() => {
        this.unknown.set(false);
        this.accounts.identify().catch(() => this.unknown.set(true));
      });
    });
  }
}
