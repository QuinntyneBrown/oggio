import { Component, input, output, model } from '@angular/core';
import { Icon } from '../icon/icon';
import { NgTemplateOutlet } from '@angular/common';

@Component({
  styleUrl: './chip.scss',
  selector: 'og-chip',
  host: { class: 'og-ui' },
  imports: [Icon, NgTemplateOutlet],
  templateUrl: './chip.html',
})
export class Chip {
  readonly selected = model(false);
  readonly toggled = output<void>();
  readonly removed = output<void>();
  readonly mode = input<'toggle' | 'more' | 'remove' | 'checkbox' | 'radio'>('toggle');
  readonly name = input('');
  readonly value = input('');
  readonly label = input('');
  /** One of a set of equal tiles, with its check at the right. */
  readonly tile = input(false);
  readonly disabled = input(false);
  /** Choosing a chosen radio again clears it. Native radios cannot be cleared. */
  readonly clearable = input(false);
  toggle() {
    if (this.mode() !== 'more') this.selected.set(this.mode() === 'radio' || !this.selected());
    this.toggled.emit();
  }
  /** A click on an unchosen radio arrives here before its change event, so it is left alone. */
  protected clear(key?: KeyboardEvent) {
    if (!this.clearable()) return;
    // Browsers differ on whether Space clicks a chosen radio, so the key is handled here.
    if (key && (key.repeat || this.selected())) key.preventDefault();
    if (key?.repeat || !this.selected()) return;
    this.selected.set(false);
    this.toggled.emit();
  }
}
