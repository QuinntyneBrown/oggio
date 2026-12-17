import { Component, input, model } from '@angular/core';

import type { FormCheckboxControl } from '@angular/forms/signals';
import { Control } from '../control';
@Component({
  styleUrl: './checkbox.scss',
  selector: 'og-checkbox',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './checkbox.html',
})
export class Checkbox extends Control implements FormCheckboxControl {
  readonly checked = model<boolean>(false);
  readonly hint = input('');
  /** Keeps the label for screen readers when the row beside the box already shows it. */
  readonly hideLabel = input(false);
  /** The id of text elsewhere that describes the choice. */
  readonly describedBy = input('');
  readonly indeterminate = input(false);
}
