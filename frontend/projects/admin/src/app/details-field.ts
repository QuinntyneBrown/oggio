import { Component, computed, DOCUMENT, inject, input, viewChild } from '@angular/core';
import { FormField as BindField, type FieldTree } from '@angular/forms/signals';
import { FormField, Textarea, TextField } from '@oggio/components';
import { remaining, textFields, type TextKey } from './details-model';

/** One optional text detail: its label, where it appears, what remains and what is wrong. */
@Component({
  selector: 'og-details-field',
  imports: [BindField, FormField, Textarea, TextField],
  template: `<og-form-field
    [label]="meta().label"
    [help]="meta().hint"
    [error]="error()"
    [counter]="left()"
  >
    @if (meta().rows; as rows) {
      <og-textarea [rows]="rows" [formField]="field()" />
    } @else {
      <og-text-field [formField]="field()" />
    }
  </og-form-field>`,
  styles: `
    :host {
      display: block;
      min-width: 0;
    }
  `,
})
export class DetailsField {
  readonly key = input.required<TextKey>();
  readonly field = input.required<FieldTree<string>>();
  readonly error = input('');
  private readonly document = inject(DOCUMENT);
  private readonly box = viewChild.required(FormField);
  protected readonly meta = computed(
    (): { label: string; hint: string; rows?: number } => textFields[this.key()],
  );
  protected readonly left = computed(() => remaining(this.key(), this.field()().value()));
  /** The id of the text box, for a link in the error summary. */
  get controlId() {
    return this.box().controlId;
  }
  focus() {
    this.document.getElementById(this.controlId)?.focus();
  }
}
