import { Privacy } from './privacy/privacy';
import { Header, Wordmark } from '@oggio/components';
import { Component, computed, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { Router, RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';
import { product, FAMILY } from '@oggio/api';

@Component({
  imports: [RouterOutlet, Wordmark, Header, Privacy, RouterLink, RouterLinkActive],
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
  protected readonly tabs = computed(
    () => this.api.state()?.next === null && !this.path()?.startsWith('/setup/'),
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
