import { Component, input, model } from '@angular/core';

import type { FormCheckboxControl } from '@angular/forms/signals';
import { Control } from '../control';
@Component({
  styleUrl: './switch.scss',
  selector: 'og-switch',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './switch.html',
})
export class Switch extends Control implements FormCheckboxControl {
  readonly checked = model<boolean>(false);
  readonly hint = input('');
  /** Ids of a label and hint drawn outside the switch, such as in a preference row. */
  readonly labelledby = input('');
  readonly describedby = input('');
  readonly busy = input(false);
}
