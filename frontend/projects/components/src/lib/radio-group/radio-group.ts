import { Component, input, model } from '@angular/core';
import { OptionCard } from '../option-card/option-card';
import type { FormValueControl } from '@angular/forms/signals';
import { Control, Choice } from '../control';
@Component({
  styleUrl: './radio-group.scss',
  selector: 'og-radio-group',
  host: { class: 'og-ui' },
  imports: [OptionCard],
  templateUrl: './radio-group.html',
})
export class RadioGroup extends Control implements FormValueControl<string> {
  readonly value = model<string>('');
  readonly options = input.required<readonly Choice[]>();
  readonly cards = input(false);
  /** Each choice in its own box with the radio at its start, in one column or side by side: Role choice. */
  readonly boxed = input<false | 'column' | 'row'>(false);
  /** Cards per row from SM: two by default, three for a short set such as cars. */
  readonly columns = input<2 | 3>(2);
  /** Fill the chosen card with ink instead of ticking it, as for the cars. */
  readonly solid = input(false);
  readonly hideLabel = input(false);
  readonly describedBy = input<string | null>(null);
}
