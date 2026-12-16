import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { FAMILY } from '@oggio/api';
import { AppearanceSwitch, List, PageHeading, Panel, RowLink, Toast } from '@oggio/components';
import { Privacy } from '../privacy/privacy';
import { householdAnswers } from './answers';

@Component({
  selector: 'og-household',
  host: { class: 'og-ui' },
  imports: [AppearanceSwitch, List, PageHeading, Panel, RowLink, Privacy, Toast],
  templateUrl: './household.html',
  styleUrl: './household.scss',
})
export class Household {
  private readonly state = inject(FAMILY).state;
  protected readonly groups = computed(() => {
    const state = this.state();
    return state ? householdAnswers(state) : [];
  });
  // Navigation info lasts for a single transition. Refresh and Back never replay the toast.
  protected readonly saved = signal(
    inject(Router).currentNavigation()?.extras.info === 'household-saved',
  );
}
