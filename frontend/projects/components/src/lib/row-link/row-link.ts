import { Destination } from '../destination';
import { booleanAttribute, Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  styleUrl: './row-link.scss',
  selector: 'og-row-link',
  host: { class: 'og-ui' },
  imports: [Destination, Icon],
  templateUrl: './row-link.html',
})
export class RowLink {
  readonly label = input.required<string>();
  readonly value = input('');
  readonly href = input.required<string>();
  readonly columns = input(false, { transform: booleanAttribute });
  /** In a side panel: the small type at every width, and a value that stays on one line. */
  readonly compact = input(false, { transform: booleanAttribute });
}
