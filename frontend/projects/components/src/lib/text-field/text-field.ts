import { Component, input, model } from '@angular/core';

import type { FormValueControl } from '@angular/forms/signals';
import { Control } from '../control';
@Component({
  styleUrl: './text-field.scss',
  selector: 'og-text-field',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './text-field.html',
})
export class TextField extends Control implements FormValueControl<string> {
  readonly value = model<string>('');
  readonly inputMode = input<'text' | 'numeric' | 'email' | 'tel' | 'decimal'>('text');
  readonly placeholder = input('');
  readonly readonly = input(false);
  readonly maxLength = input<number>();
  readonly autocomplete = input<string | null>(null);
  readonly type = input<'text' | 'email' | 'tel' | 'time' | 'search' | 'password' | 'url'>('text');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  /** `age` sizes the box to a two- or three-digit number instead of the full column. */
  readonly width = input<'full' | 'age'>('full');
}
