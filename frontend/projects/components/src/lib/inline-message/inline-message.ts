import { Component, input } from '@angular/core';
import { Icon, type IconName } from '../icon/icon';

@Component({
  styleUrl: './inline-message.scss',
  selector: 'og-inline-message',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './inline-message.html',
})
export class InlineMessage {
  readonly icon = input<IconName>();
  /** False when something else already says it, so the words are seen but not read out. */
  readonly live = input(true);
  readonly tone = input<'hint' | 'pending' | 'success' | 'danger'>('hint');
}
