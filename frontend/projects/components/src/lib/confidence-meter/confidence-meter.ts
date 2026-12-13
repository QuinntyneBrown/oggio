import { Component, input } from '@angular/core';

export type ConfidenceLevel = 'verified' | 'likely' | 'early';
export interface DayPreview {
  date: string;
  name?: string;
  pick?: string;
  confidence?: ConfidenceLevel;
  note?: string;
  tag?: string;
  warning?: boolean;
}
@Component({
  selector: 'og-confidence-meter',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './confidence-meter.html',
})
export class ConfidenceMeter {
  readonly level = input.required<ConfidenceLevel>();
  protected readonly labels = { verified: 'Verified', likely: 'Likely', early: 'Early look' };
}
