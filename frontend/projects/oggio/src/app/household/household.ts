import { Component, computed, inject } from '@angular/core';
import { FAMILY } from '@oggio/api';
import { AppearanceSwitch, List, PageHeading, Panel, RowLink } from '@oggio/components';
import { Privacy } from '../privacy/privacy';

@Component({
  selector: 'og-household',
  host: { class: 'og-ui' },
  imports: [AppearanceSwitch, List, PageHeading, Panel, RowLink, Privacy],
  templateUrl: './household.html',
  styleUrl: './household.scss',
})
export class Household {
  private readonly state = inject(FAMILY).state;
  protected readonly rows = computed(() => {
    const state = this.state();
    if (!state) return [];
    const answers = new Map(state.steps.map((step) => [step.key, step.values]));
    const answer = (key: string) => answers.get(key)?.[0] ?? '';
    const person = (id: string) => answer(id + '-name') + ', ' + answer(id + '-age');
    const rows = [{ key: 'name', label: 'You', value: answer('name') }];

    if (answer('partner-name')) {
      const interests = answers.get('partner-interests')?.join(', ');
      rows.push({
        key: 'partner-name',
        label: 'Partner',
        value: [person('partner'), interests].filter(Boolean).join(' · '),
      });
    }
    const children = [];
    for (let i = 1; answer(`child${i}-name`); i++) children.push(person(`child${i}`));
    if (children.length) {
      rows.push({ key: 'child1-name', label: 'Children', value: children.join(' · ') });
    }

    const cars = answer('cars');
    const mode = cars === 'None' ? 'No car' : cars === 'One' ? 'One car' : 'Two or more cars';
    const minutes = state.travelLimit ?? answer('travel');
    rows.push(
      { key: 'faith', label: 'Faith', value: answer('faith') || 'Not shared' },
      { key: 'location', label: 'Where you live', value: state.placeName || 'Saved location' },
      { key: 'cars', label: 'Getting about', value: mode + ' · up to ' + minutes + ' min' },
    );
    return rows;
  });
}
