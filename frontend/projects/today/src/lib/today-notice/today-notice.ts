import { Component, effect, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  imports: [RouterLink],
  selector: 'og-today-notice',
  styleUrl: './today-notice.scss',
  templateUrl: './today-notice.html',
  host: { role: 'status', 'aria-live': 'polite' },
})
export class TodayNotice {
  readonly kind = input.required<'success' | 'info' | 'warning'>();
  readonly name = input<string>();
  readonly dismissed = output<void>();
  constructor() {
    effect((cleanup) => {
      if (this.kind() !== 'info') return;
      const timer = setTimeout(() => this.dismissed.emit(), 4500);
      cleanup(() => clearTimeout(timer));
    });
  }
}
