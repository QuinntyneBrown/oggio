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
  /** Cards per row from SM: two by default, three for a short set such as cars. */
  readonly columns = input<2 | 3>(2);
  readonly hideLabel = input(false);
  readonly describedBy = input<string | null>(null);
}
