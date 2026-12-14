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
  readonly type = input<'text' | 'email' | 'tel' | 'time' | 'search' | 'password' | 'url'>('text');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  /** `age` sizes the box to a two- or three-digit number instead of the full column. */
  readonly width = input<'full' | 'age'>('full');
  /** A leading icon, such as `search`, drawn inside the field. */
  readonly icon = input<IconName | null>(null);
  /** Extra ids for `aria-describedby`, added to the form field's help and error. */
  readonly describedBy = input('');
  readonly spellcheck = input<boolean | null>(null);
  protected readonly describedByIds = computed(
    () => [this.description(), this.describedBy()].filter(Boolean).join(' ') || null,
  );
}
