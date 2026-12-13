import { Component, input, signal } from '@angular/core';

@Component({
  styleUrl: './tooltip.scss',
  selector: 'og-tooltip',
  host: { class: 'og-ui', '(document:keydown.escape)': 'dismissed.set(true)' },
  imports: [],
  templateUrl: './tooltip.html',
})
export class Tooltip {
  readonly tipId = input.required<string>();
  readonly text = input.required<string>();
  protected dismissed = signal(false);
}
