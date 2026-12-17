import { Component, input } from '@angular/core';
import { Icon, type IconName } from '../icon/icon';

/** One fact about an event. The term is read aloud and hidden from sight. */
export interface Fact {
  term: string;
  icon: IconName;
  value: string;
  /** A smaller second line, such as the address under the venue. */
  note?: string;
}

/** What a family needs to decide, at a glance. A fact Oggio does not hold has no row. */
@Component({
  selector: 'og-fact-list',
  host: { class: 'og-ui' },
  imports: [Icon],
  styleUrl: './fact-list.scss',
  templateUrl: './fact-list.html',
})
export class FactList {
  readonly facts = input.required<readonly Fact[]>();
}
