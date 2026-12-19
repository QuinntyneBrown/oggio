import { Component, input, model } from '@angular/core';
import { Icon, type IconName } from '../icon/icon';

export interface ChipRowOption {
  readonly value: string;
  readonly label: string;
}

/**
 * A named row of single-choice pill chips (L2-415). Each chip is its own button with `aria-pressed`.
 * With `clearable`, pressing the chosen chip again clears the choice.
 */
@Component({
  selector: 'og-chip-row',
  imports: [Icon],
  host: { class: 'og-ui' },
  styleUrl: './chip-row.scss',
  template: `
    <div class="row" role="group" [attr.aria-label]="label()">
      @if (lead()) {
        <span class="lead" aria-hidden="true">
          @if (icon(); as name) {
            <og-icon [name]="name" />
          }
          {{ lead() }}
        </span>
      }
      @for (option of options(); track option.value) {
        <button
          type="button"
          class="chip"
          [attr.aria-pressed]="value() === option.value"
          [disabled]="disabled()"
          (click)="choose(option.value)"
        >
          {{ option.label }}
        </button>
      }
    </div>
  `,
})
export class ChipRow {
  /** The group's accessible name. */
  readonly label = input.required<string>();
  readonly options = input.required<readonly ChipRowOption[]>();
  readonly value = model<string | null>(null);
  /** Pressing the chosen chip again clears it. */
  readonly clearable = input(false);
  readonly disabled = input(false);
  /** A visible word before the chips, such as "When". */
  readonly lead = input('');
  readonly icon = input<IconName | null>(null);

  protected choose(value: string) {
    this.value.set(this.clearable() && this.value() === value ? null : value);
  }
}
