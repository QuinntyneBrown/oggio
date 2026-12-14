import { Component, input, model, computed } from '@angular/core';

import type { FormValueControl } from '@angular/forms/signals';
import { Control } from '../control';
export interface CalendarDay {
  date: string;
  label: string;
  disabled?: boolean;
  confidence?: 'verified' | 'likely' | 'early';
}
@Component({
  styleUrl: './date-picker.scss',
  selector: 'og-date-picker',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './date-picker.html',
})
export class DatePicker extends Control implements FormValueControl<string> {
  readonly value = model<string>('');
  readonly min = input<string>();
  readonly max = input<string>();
  protected outsideLimits(date: string) {
    const min = this.min(),
      max = this.max();
    return !!((min && date < min) || (max && date > max));
  }
  readonly days = input<readonly CalendarDay[]>([]);
  readonly showLegend = input(false);
  readonly firstColumn = computed(() =>
    this.days().length ? new Date(this.days()[0].date).getUTCDay() || 7 : 1,
  );
}
