import { Component, input, model } from '@angular/core';

import type { FormValueControl } from '@angular/forms/signals';
import { Control } from '../control';
@Component({
  styleUrl: './textarea.scss',
  selector: 'og-textarea',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './textarea.html',
})
export class Textarea extends Control implements FormValueControl<string> {
  readonly value = model<string>('');
  readonly placeholder = input('');
  readonly readonly = input(false);
  readonly maxLength = input<number>();
  readonly autocomplete = input<string | null>(null);
  readonly rows = input(4);
  readonly spellcheck = input<boolean | null>(null);
}
