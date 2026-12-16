import { Component, computed, input } from '@angular/core';
import { scoreVerdict } from './verdict';

/** The verdict's shape. It sits beside the number or "New", which carry the name for screen readers. */
@Component({
  selector: 'og-score-mark',
  host: { class: 'og-ui', '[class]': '"mark--" + size()' },
  styleUrl: './score-mark.scss',
  template: `<svg [class]="'mark mark--' + verdict()" aria-hidden="true" viewBox="0 0 100 100">
    <circle class="mark__ring" cx="50" cy="50" r="41.5" />
    @switch (verdict()) {
      @case ('skip') {
        <rect class="mark__dot" x="33" y="44" width="34" height="12" rx="6" />
      }
      @case ('new') {}
      @default {
        <circle class="mark__dot" cx="50" cy="50" [attr.r]="verdict() === 'worth' ? 15 : 17" />
      }
    }
  </svg>`,
})
export class ScoreMark {
  readonly score = input.required<number | null>();
  readonly size = input<'sm' | 'md' | 'xl'>('md');
  protected readonly verdict = computed(() => scoreVerdict(this.score()).kind);
}
