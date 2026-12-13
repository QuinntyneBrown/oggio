import { Component, input, model } from '@angular/core';

import type { FormValueControl } from '@angular/forms/signals';
import { Control } from '../control';
@Component({
  selector: 'og-slider',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './slider.html',
})
export class Slider extends Control implements FormValueControl<number> {
  readonly value = model<number>(0);
  readonly min = input<number>();
  readonly max = input<number>();
  readonly step = input(1);
  readonly unit = input('');
}
