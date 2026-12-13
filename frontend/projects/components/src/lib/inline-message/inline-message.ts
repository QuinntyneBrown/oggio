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
  readonly tone = input<'hint' | 'pending' | 'success' | 'danger'>('hint');
}
