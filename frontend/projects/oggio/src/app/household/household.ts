import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ACCOUNTS, FAMILY, PersonalisationClient } from '@oggio/api';
import { AppearanceSwitch, List, PageHeading, Panel, RowLink, Toast } from '@oggio/components';
import { Privacy } from '../privacy/privacy';
import { householdAnswers, tasteSummary } from './answers';

@Component({
  selector: 'og-household',
  host: { class: 'og-ui' },
  imports: [AppearanceSwitch, List, PageHeading, Panel, RowLink, Privacy, Toast],
  templateUrl: './household.html',
  styleUrl: './household.scss',
})
export class Household {
  private readonly state = inject(FAMILY).state;
  private readonly account = inject(ACCOUNTS).account;
  /** L2-219: a signed-in family's household is kept with its account, not only on this browser. */
  protected readonly signedIn = computed(() => !!this.account());
  protected readonly groups = computed(() => {
    const state = this.state();
    return state ? householdAnswers(state) : [];
  });
  /** The row works without its summary, so a failed read keeps the general words (L2-305). */
  protected readonly taste = signal('What you’re into');
  // Navigation info lasts for a single transition. Refresh and Back never replay the toast.
  protected readonly saved = signal(
    inject(Router).currentNavigation()?.extras.info === 'household-saved',
  );

  constructor() {
    inject(PersonalisationClient)
      .read()
      .then(
        (view) => this.taste.set(tasteSummary(view)),
        () => undefined,
      );
  }
}
