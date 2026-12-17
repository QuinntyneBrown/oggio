import { travelStep } from '@oggio/api';
import { Component, computed, input, model } from '@angular/core';
import { Icon, RadioGroup, type Choice } from '@oggio/components';

@Component({
  selector: 'og-driving-fields',
  imports: [Icon, RadioGroup],
  host: { class: 'og-ui' },
  styleUrl: './driving-fields.scss',
  templateUrl: './driving-fields.html',
})
export class DrivingFields {
  readonly cars = model.required<number>();
  readonly minutes = model.required<number>();
  readonly errors = input.required<Record<string, string[]>>();
  protected readonly travelStep = travelStep;
  protected readonly options: Choice[] = [
    { value: '0', label: 'None', hint: 'Walk, bike or bus', icon: 'bike' },
    { value: '1', label: 'One', hint: 'One driver at a time', icon: 'car' },
    { value: '2', label: 'Two or more', hint: 'Can split up', icon: 'car-front' },
  ];
  protected readonly ticks = [5, 15, 30, 45, 60];
  // Undo the fixed time and route allowance from StraightLine.Minutes (L2-024).
  protected readonly km = computed(() => {
    const [overhead, speed] = this.cars() ? [4, 35] : [1, 4.5];
    return Math.max(1, Math.round(((this.minutes() - overhead) * speed) / (60 * 1.25)));
  });
  protected readonly radius = computed(() => Math.max(10, (74 * this.minutes()) / 60));
}
