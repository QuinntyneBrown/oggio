import { Component, input, model } from '@angular/core';
import { Chip } from '../chip/chip';
import type { FormValueControl } from '@angular/forms/signals';
import { Control, Choice } from '../control';
@Component({
  styleUrl: './chip-group.scss',
  selector: 'og-chip-group',
  host: { class: 'og-ui' },
  imports: [Chip],
  templateUrl: './chip-group.html',
})
export class ChipGroup extends Control implements FormValueControl<string[]> {
  readonly value = model<string[]>([]);
  readonly options = input.required<readonly Choice[]>();
  readonly buttons = input(false);
  readonly hideLabel = input(false);
  readonly describedBy = input<string | null>(null);
  readonly single = input(false);
  readonly allowClear = input(false);
  readonly large = input(false);
  readonly layout = input<'chip-group' | 'chip-grid' | 'chip-grid chip-grid--4' | 'weekday-grid'>(
    'chip-group',
  );
  toggle(v: string) {
    this.value.update((old) => {
      if (this.single()) return this.allowClear() && old.includes(v) ? [] : [v];
      return old.includes(v) ? old.filter((x) => x !== v) : [...old, v];
    });
    this.touch.emit();
  }
}
