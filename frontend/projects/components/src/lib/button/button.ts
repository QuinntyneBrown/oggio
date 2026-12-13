import { Component, input, output } from '@angular/core';

@Component({
  selector: 'og-button',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './button.html',
})
export class Button {
  readonly variant = input<
    'primary' | 'secondary' | 'ghost' | 'link' | 'danger' | 'danger-quiet' | 'tile'
  >('primary');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  readonly block = input(false);
  readonly iconOnly = input(false);
  readonly label = input('');
  readonly describedBy = input('');
  readonly disabled = input(false);
  readonly loading = input(false);
  readonly submit = input(false);
  readonly activated = output<void>();
}
