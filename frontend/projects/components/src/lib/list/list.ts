import { Component, booleanAttribute, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { NgTemplateOutlet } from '@angular/common';

/**
 * A list with a hairline between rows and above and below the list. Rows come from `items`,
 * or are projected as `<li>` elements holding any row component.
 */
@Component({
  styleUrl: './list.scss',
  selector: 'og-list',
  host: { class: 'og-ui' },
  imports: [Icon, NgTemplateOutlet],
  templateUrl: './list.html',
})
export class List {
  readonly items = input<readonly { title: string; meta?: string; href?: string }[]>([]);
  /** Accessible name of the list, for a list that no heading or landmark names. */
  readonly label = input<string>();
  /** Lays the rows out in two columns from XL. */
  readonly columns = input(false, { transform: booleanAttribute });
  /** Lines only between the rows, for a list inside a panel. */
  readonly inner = input(false, { transform: booleanAttribute });
}
