import { Component, input, model } from '@angular/core';

import type { FormValueControl } from '@angular/forms/signals';
import { Control } from '../control';
@Component({
  styleUrl: './slider.scss',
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
  readonly startLabel = input('');
  readonly endLabel = input('');
  readonly accessibleUnit = input('');
  readonly hintId = input<string | null>(null);
  readonly unit = input('');
  /** Values labelled between the ends from LG, where the slider is wide enough. */
  readonly ticks = input<readonly number[]>([]);
  protected at(tick: number) {
    const min = this.min() ?? 0;
    return (tick - min) / ((this.max() ?? 100) - min);
  }
}
