import { Component, input, model } from '@angular/core';

import type { FormValueControl } from '@angular/forms/signals';
import { Control, Choice } from '../control';
@Component({
  styleUrl: './select.scss',
  selector: 'og-select',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './select.html',
})
export class Select extends Control implements FormValueControl<string> {
  readonly value = model<string>('');
  readonly options = input.required<readonly Choice[]>();
  readonly placeholder = input('');
  readonly busy = input(false);
}
