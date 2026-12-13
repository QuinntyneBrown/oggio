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
  readonly large = input(false);
  readonly disabled = input(false);
  readonly exclusive = input(false);
  toggle() {
    if (this.mode() !== 'more')
      this.selected.set(this.exclusive() || this.mode() === 'radio' || !this.selected());
    this.toggled.emit();
  }
}
