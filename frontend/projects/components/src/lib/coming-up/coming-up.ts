import { Component, input } from '@angular/core';
import { ConfidenceMeter } from '../confidence-meter/confidence-meter';
import { Icon } from '../icon/icon';
import type { DayPreview } from '../confidence-meter/confidence-meter';
@Component({
  selector: 'og-coming-up',
  host: { class: 'og-ui' },
  imports: [ConfidenceMeter, Icon],
  templateUrl: './coming-up.html',
})
export class ComingUp {
  readonly days = input.required<readonly DayPreview[]>();
  readonly emptyText = input('A day at home');
  readonly heading = input('Coming up');
  readonly href = input('');
  readonly more = input('See more');
}
