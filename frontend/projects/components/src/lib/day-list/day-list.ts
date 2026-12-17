import { NotInterestedButton } from '../not-interested/not-interested';
import { Component, input, output } from '@angular/core';
import { EventScore } from '../event-score/event-score';
import { ConfidenceMeter } from '../confidence-meter/confidence-meter';
import { Icon } from '../icon/icon';
import type { DayPreview } from '../confidence-meter/confidence-meter';
@Component({
  styleUrl: './day-list.scss',
  selector: 'og-day-list',
  host: { class: 'og-ui' },
  imports: [NotInterestedButton, EventScore, ConfidenceMeter, Icon],
  templateUrl: './day-list.html',
})
export class DayList {
  readonly browse = output<string>();
  readonly days = input.required<readonly DayPreview[]>();
  readonly emptyText = input('A day at home');
}
