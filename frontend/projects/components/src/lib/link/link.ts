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
  /** Styles the link as a button of this variant, at the button's default size and as wide as its label. */
  readonly variant = input<'primary' | 'secondary' | 'accent' | 'ghost' | null>(null);
  /** The height of a button-styled link. */
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  /** A button-styled link that fills its row. */
  readonly block = input(false);
  /** Saves the destination as a file instead of opening it. */
  readonly download = input(false);
  /** Set to false for an external link that has an icon of its own, so no arrow follows the words. */
  readonly arrow = input(true);
  /** Set to `sm` for a button-styled link that fills its row below SM, as page actions do on a phone. */
  readonly blockBelow = input<'' | 'sm'>('');
}
