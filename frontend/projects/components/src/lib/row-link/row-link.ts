import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  selector: 'og-row-link',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './row-link.html',
})
export class RowLink {
  readonly label = input.required<string>();
  readonly value = input('');
  readonly href = input.required<string>();
}
