import { Component, input, model, computed } from '@angular/core';

import type { FormValueControl } from '@angular/forms/signals';
import { Control } from '../control';
export interface CalendarDay {
  date: string;
  /** The button's whole name: the date, then everything else the day shows. */
  label: string;
  /** The day's pick, drawn from XL where a day is wide enough. `label` must name it too. */
  title?: string;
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
  protected readonly weekdays = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
  readonly firstColumn = computed(() =>
    this.days().length ? new Date(this.days()[0].date).getUTCDay() || 7 : 1,
  );
}
