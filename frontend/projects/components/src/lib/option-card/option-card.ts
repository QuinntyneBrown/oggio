import { Component, input, output } from '@angular/core';
import { Icon, type IconName } from '../icon/icon';
import { uniqueId } from '../unique-id';

@Component({
  styleUrl: './option-card.scss',
  selector: 'og-option-card',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './option-card.html',
})
export class OptionCard {
  readonly name = input.required<string>();
  readonly option = input.required<string>();
  readonly icon = input<IconName>();
  /**
   * The group's answer. The card keeps no copy: two quick keys can both arrive before the page is
   * drawn again, and a card that still thought it was chosen would not report the second.
   */
  readonly value = input('');
  readonly valueChange = output<string>();
  readonly hint = input('');
  /** Fill the chosen card with ink instead of ticking it, as for the cars. */
  readonly solid = input(false);
  readonly disabled = input(false);
  readonly required = input(false);
  readonly touch = output<void>();
  protected readonly id = uniqueId();
}
