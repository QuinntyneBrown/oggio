import { travelStep } from '@oggio/api';
import { Component, computed, input, model } from '@angular/core';
import { Icon, InlineMessage } from '@oggio/components';

@Component({
  selector: 'og-driving-fields',
  imports: [Icon, InlineMessage],
  host: { class: 'og-ui' },
  styleUrl: './driving-fields.scss',
  templateUrl: './driving-fields.html',
})
export class DrivingFields {
  readonly cars = model.required<number>();
  readonly minutes = model.required<number>();
  readonly errors = input.required<Record<string, string[]>>();
  protected readonly travelStep = travelStep;
  protected readonly options = [
    { title: 'None', hint: 'Walk, bike or bus' },
    { title: 'One', hint: 'One driver at a time' },
    { title: 'Two or more', hint: 'Can split up' },
  ];
  protected readonly ticks = [5, 15, 30, 45, 60];
  // Undo the fixed time and route allowance from StraightLine.Minutes (L2-024).
  protected readonly km = computed(() => {
    const [overhead, speed] = this.cars() ? [4, 35] : [1, 4.5];
    return Math.max(1, Math.round(((this.minutes() - overhead) * speed) / (60 * 1.25)));
  });
  protected readonly radius = computed(() => Math.max(10, (74 * this.minutes()) / 60));
}
