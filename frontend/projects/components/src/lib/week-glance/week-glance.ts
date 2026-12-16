import { Component, computed, input } from '@angular/core';
import { weekdays } from '../plan-form/plan-form';

export interface WeekPlan {
  day: string;
  start: string;
  end: string;
  name: string;
  who: string;
}

// The strip runs from 08:00 to 20:00. Travel is shaded for half an hour either side.
const FIRST = 8 * 60;
const LENGTH = 12 * 60;
const NARROWEST = 4;
const TRAVEL = (30 / LENGTH) * 100;

/** A plan's place on the strip, in percent. A time outside the strip is held at its edge. */
export function weekBlock(start: string, end: string) {
  const at = (value: string) => {
    const [hours, minutes] = value.split(':').map(Number);
    return Math.min(100, Math.max(0, ((hours * 60 + minutes - FIRST) / LENGTH) * 100));
  };
  const span = Math.max(NARROWEST, at(end) - at(start));
  return { from: Math.min(at(start), 100 - span), span };
}

@Component({
  selector: 'og-week-glance',
  host: { class: 'og-ui' },
  styleUrl: './week-glance.scss',
  templateUrl: './week-glance.html',
})
export class WeekGlance {
  readonly plans = input<WeekPlan[]>([]);
  protected readonly travel = TRAVEL;
  protected readonly days = computed(() =>
    weekdays.map((day) => ({
      day,
      plans: this.plans()
        .filter((plan) => plan.day === day)
        .map((plan) => ({ ...plan, ...weekBlock(plan.start, plan.end) })),
    })),
  );
}
