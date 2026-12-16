import type { PublicScore } from '@oggio/api';
import { Component, input } from '@angular/core';

export type ConfidenceLevel = 'verified' | 'likely' | 'early';
export interface DayPreview {
  date: string;
  isoDate?: string;
  optionCount?: number;
  name?: string;
  pick?: string;
  confidence?: ConfidenceLevel;
  note?: string;
  tag?: string;
  warning?: boolean;
  eventId?: string;
  score?: PublicScore;
}
@Component({
  styleUrl: './confidence-meter.scss',
  selector: 'og-confidence-meter',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './confidence-meter.html',
})
export class ConfidenceMeter {
  readonly level = input.required<ConfidenceLevel>();
  protected readonly labels = { verified: 'Verified', likely: 'Likely', early: 'Early look' };
}

export function confidenceLevel(label: string): ConfidenceLevel | undefined {
  switch (label) {
    case 'Verified':
      return 'verified';
    case 'Likely':
      return 'likely';
    case 'Early look':
      return 'early';
    default:
      return undefined;
  }
}
