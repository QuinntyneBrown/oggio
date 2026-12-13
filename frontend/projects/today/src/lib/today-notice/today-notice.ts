import { Component, effect, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  imports: [RouterLink],
  selector: 'og-today-notice',
  styleUrl: './today-notice.scss',
  templateUrl: './today-notice.html',
  host: {
    role: 'status',
    'aria-live': 'polite',
    '(pointerenter)': 'hovered.set(true)',
    '(pointerleave)': 'hovered.set(false)',
    '(focusin)': 'focused.set(true)',
    '(focusout)': 'focused.set(false)',
  },
})
export class TodayNotice {
  readonly kind = input.required<'success' | 'info' | 'warning'>();
  readonly name = input<string>();
  readonly dismissed = output<void>();
  protected readonly hovered = signal(false);
  protected readonly focused = signal(false);
  constructor() {
    effect((cleanup) => {
      if (this.kind() !== 'info' || this.hovered() || this.focused()) return;
      const timer = setTimeout(() => this.dismissed.emit(), 4500);
      cleanup(() => clearTimeout(timer));
    });
  }
}
