import { Component, input } from '@angular/core';
import { PickCard } from '../pick-card/pick-card';
import type { Pick } from '@oggio/api';
@Component({
  styleUrl: './pick-summary.scss',
  selector: 'og-pick-summary',
  host: { class: 'og-ui' },
  imports: [PickCard],
  templateUrl: './pick-summary.html',
})
export class PickSummary {
  readonly pick = input.required<Pick>();
}
