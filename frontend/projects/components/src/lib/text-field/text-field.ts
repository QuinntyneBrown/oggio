import { Component, computed, input, model } from '@angular/core';

import { NgTemplateOutlet } from '@angular/common';
import type { FormValueControl } from '@angular/forms/signals';
import { Control } from '../control';
import { Icon, type IconName } from '../icon/icon';
@Component({
  styleUrl: './text-field.scss',
  selector: 'og-text-field',
  host: { class: 'og-ui' },
  imports: [Icon, NgTemplateOutlet],
  templateUrl: './text-field.html',
})
export class TextField extends Control implements FormValueControl<string> {
  readonly value = model<string>('');
  readonly inputMode = input<'text' | 'numeric' | 'email' | 'tel' | 'decimal'>('text');
  readonly placeholder = input('');
  readonly readonly = input(false);
  readonly maxLength = input<number>();
  readonly autocomplete = input<string | null>(null);
  /** The word on the Enter key of a phone's keyboard, such as `next`. */
  readonly enterKeyHint = input<string | null>(null);
  readonly type = input<'text' | 'email' | 'tel' | 'time' | 'search' | 'password' | 'url'>('text');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  /** `age` sizes the box to a two- or three-digit number instead of the full column. */
  readonly width = input<'full' | 'age'>('full');
  /** A leading icon, such as `search`, drawn inside the field. */
  readonly icon = input<IconName | null>(null);
  /** Fixed words joined to the start of the box, such as the start of an address. */
  readonly prefix = input('');
  /** Removes what the field cannot hold as it is typed, keeping the caret beside the last letter kept. */
  readonly clean = input<(words: string) => string>((words) => words);
  /** Extra ids for `aria-describedby`, added to the form field's help and error. */
  readonly describedBy = input('');
  readonly spellcheck = input<boolean | null>(null);
  protected readonly describedByIds = computed(
    () => [this.description(), this.describedBy()].filter(Boolean).join(' ') || null,
  );
  protected typed(box: HTMLInputElement) {
    const clean = this.clean();
    const words = clean(box.value);
    if (words !== box.value) {
      const caret = clean(box.value.slice(0, box.selectionStart ?? undefined)).length;
      box.value = words;
      box.setSelectionRange(caret, caret);
    }
    this.value.set(words);
  }
}
