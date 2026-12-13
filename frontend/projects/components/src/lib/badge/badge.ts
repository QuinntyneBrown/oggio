import { Component, input } from '@angular/core';

@Component({
  styleUrl: './badge.scss',
  selector: 'og-badge',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './badge.html',
})
export class Badge {
  readonly tone = input<'neutral' | 'info' | 'success' | 'warning' | 'danger'>('neutral');
  readonly solid = input(false);
  readonly count = input(false);
}
