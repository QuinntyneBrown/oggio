import { Component, computed, input, output } from '@angular/core';

import { Control } from '../control';
@Component({
  styleUrl: './file-field.scss',
  selector: 'og-file-field',
  host: { class: 'og-ui' },
  templateUrl: './file-field.html',
})
export class FileField extends Control {
  readonly multiple = input(false);
  /** File extensions or media types the picker offers, such as `.ics,.json`. */
  readonly accept = input('');
  /** Extra ids for `aria-describedby`, added to the form field's help and error. */
  readonly describedBy = input('');
  /** The files of each choice. The field then clears, so the same file can be chosen again. */
  readonly selected = output<File[]>();
  protected readonly describedByIds = computed(
    () => [this.description(), this.describedBy()].filter(Boolean).join(' ') || null,
  );
  protected choose(el: HTMLInputElement) {
    const files = Array.from(el.files ?? []);
    el.value = '';
    if (files.length) this.selected.emit(files);
  }
}
