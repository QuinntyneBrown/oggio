import { Destination } from '../destination';
import { Component, input } from '@angular/core';
import { ConfidenceMeter } from '../confidence-meter/confidence-meter';

import type { DayPreview } from '../confidence-meter/confidence-meter';
@Component({
  styleUrl: './coming-up.scss',
  selector: 'og-coming-up',
  host: { class: 'og-ui' },
  imports: [Destination, ConfidenceMeter],
  templateUrl: './coming-up.html',
})
export class ComingUp {
  readonly days = input.required<readonly DayPreview[]>();
  readonly emptyText = input('A day at home');
  readonly heading = input('Coming up');
  readonly href = input('');
  readonly more = input('See more');
}
