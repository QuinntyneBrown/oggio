import { Component, input, model, output } from '@angular/core';
import { Icon } from '../icon/icon';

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
  readonly value = model('');
  readonly hint = input('');
  readonly disabled = input(false);
  readonly required = input(false);
  readonly touch = output<void>();
}
