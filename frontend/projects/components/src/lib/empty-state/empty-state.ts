import { PageHeading } from '../page-heading/page-heading';
import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { BrandMark } from '../brand-mark/brand-mark';

@Component({
  styleUrl: './empty-state.scss',
  selector: 'og-empty-state',
  host: { class: 'og-ui' },
  imports: [PageHeading, Icon, BrandMark],
  templateUrl: './empty-state.html',
})
export class EmptyState {
  readonly heading = input.required<string>();
  readonly message = input('');
  readonly compact = input(false);
  readonly error = input(false);
  readonly card = input(false);
  readonly quiet = input(false);
}
