import { Component, computed, input } from '@angular/core';
import { ScoreMark } from './score-mark';
import { scoreVerdict } from './verdict';

/** Mark and number together, read aloud as one score. */
@Component({
  selector: 'og-score-badge',
  imports: [ScoreMark],
  host: { class: 'og-ui', '[class.small]': "size() === 'sm'" },
  styleUrl: './score-badge.scss',
  template: `<og-score-mark [score]="score()" [size]="size()" />
    <b>
      @if (score() === null) {
        <span aria-hidden="true">New</span>
        <span class="sr-only">New: not enough to score yet</span>
      } @else {
        <span class="sr-only">Oggio score </span>{{ score()
        }}<span class="sr-only">, {{ verdict() }}</span>
      }
    </b>`,
})
export class ScoreBadge {
  readonly score = input.required<number | null>();
  readonly size = input<'sm' | 'md'>('md');
  protected readonly verdict = computed(() => scoreVerdict(this.score()).verdict);
}
