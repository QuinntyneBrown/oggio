import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

/** Says that the Oggio team set an event's score, and why (L2-125). */
@Component({
  selector: 'og-score-reason',
  imports: [Icon],
  styleUrl: './score-reason.scss',
  template: `<span class="by"><og-icon name="user-check" />Reviewed by Oggio</span>
    <p>“{{ reason() }}”</p>`,
})
export class ScoreReason {
  readonly reason = input.required<string>();
}
