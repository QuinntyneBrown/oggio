import { Component, input, model } from '@angular/core';

import type { FormCheckboxControl } from '@angular/forms/signals';
import { Control } from '../control';
@Component({
  selector: 'og-switch',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './switch.html',
})
export class Switch extends Control implements FormCheckboxControl {
  readonly checked = model<boolean>(false);
  readonly hint = input('');
}
