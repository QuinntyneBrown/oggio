import { Component, input, computed } from '@angular/core';

@Component({
  styleUrl: './progress-bar.scss',
  selector: 'og-progress-bar',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './progress-bar.html',
})
export class ProgressBar {
  readonly percent = input<number | null>(null);
  readonly label = input('Progress');
  readonly tone = input<'default' | 'success' | 'danger'>('default');
  protected value = computed(() => {
    const n = this.percent();
    return n === null ? null : Math.max(0, Math.min(100, n));
  });
}
