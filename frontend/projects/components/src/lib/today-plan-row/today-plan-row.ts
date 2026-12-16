import { Component, input, output, viewChild } from '@angular/core';
import { Button } from '../button/button';
import { Icon } from '../icon/icon';

/** A plan made for today from an outing. It can be removed and never changed. */
@Component({
  selector: 'og-today-plan-row',
  host: { class: 'og-ui' },
  imports: [Button, Icon],
  styleUrls: ['../plan-row/plan-row.scss', './today-plan-row.scss'],
  templateUrl: './today-plan-row.html',
})
export class TodayPlanRow {
  readonly title = input.required<string>();
  readonly start = input.required<string>();
  readonly end = input.required<string>();
  readonly venue = input('');
  readonly disabled = input(false);
  readonly remove = output<void>();
  private readonly button = viewChild.required(Button);
  focus() {
    this.button().focus();
  }
}
