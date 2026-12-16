import { Privacy } from './privacy/privacy';
import { Header, AppShell, type NavigationItem, type ShellAccount } from '@oggio/components';
import { Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { Router, RouterOutlet } from '@angular/router';
import { product, ACCOUNTS, FAMILY, OutingsClient } from '@oggio/api';
import { keepTypingInView } from './keep-typing-in-view';

@Component({
  imports: [RouterOutlet, AppShell, Header, Privacy],
  selector: 'og-root',
  styleUrl: './app.scss',

  templateUrl: './app.html',
})
export class App {
  protected readonly api = inject(FAMILY);
  protected readonly todayDate = inject(OutingsClient).todayDate;
  private readonly navigation = inject(Router).lastSuccessfulNavigation;
  protected readonly path = computed(
    () => this.navigation()?.finalUrl?.toString().split(/[?#]/)[0],
  );
  /** An answer opened from Household keeps the app shell, with Household selected (#22). */
  private readonly editing = computed(
    () =>
      !!this.path()?.startsWith('/household/edit/') ||
      (!!this.path()?.startsWith('/setup/') &&
        this.path() !== '/setup/commitments' &&
        this.navigation()?.finalUrl?.queryParamMap.get('from') === 'household'),
  );
  protected readonly tabs = computed(
    () =>
      (this.api.state()?.next === null || !!this.api.state()?.returnToHousehold) &&
      // L2-169: My Account sits in the shell and is not a tab, so none is current there.
      (this.path() === '/account' || this.items().some((item) => item.current)),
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
      current: this.path() === item.href || (this.editing() && item.href === '/household'),
    })),
  );
  private readonly accounts = inject(ACCOUNTS);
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
  protected readonly householdLabel = computed(() => {
    const state = this.api.state();
    const name = state?.steps.find((step) => step.key === 'name')?.values?.[0];
    const household = name ? name + '’s household' : 'Your household';
    return state?.placeName ? household + '\u00a0· ' + state.placeName : household;
  });
  constructor() {
    inject(Title).setTitle(product);
    keepTypingInView();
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
