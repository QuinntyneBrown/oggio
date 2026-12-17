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
  /** Equal tiles in two columns, three from SM, for a longer set of short answers such as faith. */
  readonly tiles = input(false);
  protected toggle(v: string, chosen: boolean) {
    this.value.update((old) => {
      const others = old.filter((x) => x !== v);
      if (this.single()) return chosen ? [v] : others;
      return others.length < old.length ? others : [...old, v];
    });
    this.touch.emit();
  }
}
