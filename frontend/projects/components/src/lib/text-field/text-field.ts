import { Component, input, model } from '@angular/core';

import type { FormValueControl } from '@angular/forms/signals';
import { Control } from '../control';
@Component({
  selector: 'og-text-field',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './text-field.html',
})
export class TextField extends Control implements FormValueControl<string> {
  readonly value = model<string>('');
  readonly placeholder = input('');
  readonly readonly = input(false);
  readonly maxLength = input<number>();
  readonly autocomplete = input<string | null>(null);
  readonly type = input<'text' | 'email' | 'tel' | 'time' | 'search' | 'password' | 'url'>('text');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
}
