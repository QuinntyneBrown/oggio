import { Component, input, model, output } from '@angular/core';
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
  readonly value = model('');
  readonly hint = input('');
  /** Fill the chosen card with ink instead of ticking it, as for the cars. */
  readonly solid = input(false);
  readonly disabled = input(false);
  readonly required = input(false);
  readonly touch = output<void>();
  protected readonly id = uniqueId();
}
