import { Component, input, output } from '@angular/core';
import { Icon } from '../icon/icon';
import { Button } from '../button/button';

@Component({
  selector: 'og-plan-row',
  host: { class: 'og-ui' },
  imports: [Icon, Button],
  templateUrl: './plan-row.html',
})
export class PlanRow {
  readonly day = input.required<string>();
  readonly title = input.required<string>();
  readonly start = input.required<string>();
  readonly end = input.required<string>();
  readonly person = input('');
  readonly location = input('');
  readonly disabled = input(false);
  readonly change = output<void>();
}
