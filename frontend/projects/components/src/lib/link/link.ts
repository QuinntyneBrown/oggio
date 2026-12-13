import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  selector: 'og-link',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './link.html',
})
export class Link {
  readonly href = input.required<string>();
  readonly external = input(false);
}
