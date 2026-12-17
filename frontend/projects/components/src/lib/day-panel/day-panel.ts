import { Component, input } from '@angular/core';
import { EventScore } from '../event-score/event-score';
import { ConfidenceMeter } from '../confidence-meter/confidence-meter';
import { Icon } from '../icon/icon';
import type { DayPreview } from '../confidence-meter/confidence-meter';
@Component({
  styleUrl: './day-panel.scss',
  selector: 'og-day-panel',
  host: { class: 'og-ui' },
  imports: [EventScore, ConfidenceMeter, Icon],
  templateUrl: './day-panel.html',
})
export class DayPanel {
  readonly day = input.required<DayPreview>();
  readonly emptyText = input('A day at home');
}
