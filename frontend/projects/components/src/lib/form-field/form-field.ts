import { Component, input, computed } from '@angular/core';
import { Icon } from '../icon/icon';
import { uniqueId } from '../unique-id';
@Component({
  styleUrl: './form-field.scss',
  selector: 'og-form-field',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './form-field.html',
})
export class FormField {
  readonly controlId = uniqueId();
  readonly label = input.required<string>();
  readonly optional = input(false);
  readonly help = input('');
  readonly error = input('');
  readonly counter = input('');
  readonly narrow = input(false);
  readonly description = computed(
    () =>
      [this.help() ? this.controlId + '-help' : '', this.error() ? this.controlId + '-error' : '']
        .join(' ')
        .trim() || null,
  );
}
