import { PageHeading } from '../page-heading/page-heading';
import { Component, input } from '@angular/core';
import { Icon, type IconName } from '../icon/icon';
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
  /** Another picture than the calendar, or the warning of an error. */
  readonly icon = input<IconName>();
  /** Part of a page failed and the rest is fine: the words are an alert without the red. */
  readonly alert = input(false);
  readonly card = input(false);
  readonly quiet = input(false);
}
