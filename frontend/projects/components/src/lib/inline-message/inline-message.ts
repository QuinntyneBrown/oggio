import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  selector: 'og-inline-message',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './inline-message.html',
})
export class InlineMessage {
  readonly tone = input<'hint' | 'pending' | 'success' | 'danger'>('hint');
}
