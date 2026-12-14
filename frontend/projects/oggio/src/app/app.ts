import { Privacy } from './privacy/privacy';
import { Header, AppShell, type NavigationItem } from '@oggio/components';
import { Component, computed, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { Router, RouterOutlet } from '@angular/router';
import { product, FAMILY } from '@oggio/api';

@Component({
  imports: [RouterOutlet, AppShell, Header, Privacy],
  selector: 'og-root',
  styleUrl: './app.scss',

  templateUrl: './app.html',
})
export class App {
  protected readonly api = inject(FAMILY);
  private readonly navigation = inject(Router).lastSuccessfulNavigation;
  protected readonly path = computed(
    () => this.navigation()?.finalUrl?.toString().split(/[?#]/)[0],
  );
  protected readonly tabs = computed(() => {
    const path = this.path();
    return path !== undefined && !path.startsWith('/setup/') && this.api.state()?.next === null;
  });
  private readonly destinations: readonly NavigationItem[] = [
    { label: 'Today', href: '/today', icon: 'home' },
    { label: 'Ahead', href: '/ahead', icon: 'calendar' },
    { label: 'Plans', href: '/plans', icon: 'repeat' },
    { label: 'Household', href: '/household', icon: 'users' },
  ];
  protected readonly items = computed(() =>
    this.destinations.map((item) => ({ ...item, current: this.path() === item.href })),
  );
  protected readonly householdLabel = computed(() => {
    const state = this.api.state();
    const name = state?.steps.find((step) => step.key === 'name')?.values?.[0];
    const household = name ? name + '’s household' : 'Your household';
    return state?.placeName ? household + '\u00a0· ' + state.placeName : household;
  });
  constructor() {
    inject(Title).setTitle(product);
  }
}
