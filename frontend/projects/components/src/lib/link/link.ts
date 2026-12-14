import { Destination } from '../destination';
import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  styleUrl: './link.scss',
  selector: 'og-link',
  host: { class: 'og-ui' },
  imports: [Destination, Icon],
  templateUrl: './link.html',
})
export class Link {
  readonly href = input.required<string>();
  readonly reload = input(false);
  readonly pill = input(false);
  /** Styles the link as the page's main button: a large, full-width primary pill. */
  readonly primary = input(false);
  readonly external = input(false);
}
