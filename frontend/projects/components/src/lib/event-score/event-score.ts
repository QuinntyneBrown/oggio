import { Component, computed, input, signal } from '@angular/core';
import type { PublicScore } from '@oggio/api';
import { ScoreMark } from '../score/score-mark';
import { scoreVerdict } from '../score/verdict';
import { ScoreBreakdownDialog } from './score-breakdown';
import { ScoreReason } from './score-reason';

/** An event's score on a family screen. Activating it opens the breakdown. */
@Component({
  selector: 'og-event-score',
  imports: [ScoreBreakdownDialog, ScoreMark, ScoreReason],
  host: { class: 'og-ui' },
  styleUrl: './event-score.scss',
  templateUrl: './event-score.html',
})
export class EventScore {
  readonly score = input.required<PublicScore>();
  readonly eventId = input<string>();
  /** Show the short word and, for a number the team set, its reason. */
  readonly word = input(false);
  /** With the word, also say who reviewed it and why. A pick strip keeps that behind its ⋯ (L2-237). */
  readonly reviewed = input(true);
  /** A white pill on a photo. The page puts the reason, if there is one, under the event's facts. */
  readonly pill = input(false);
  /** The breakdown loads on first use, then stays so closing returns focus here. */
  protected readonly opened = signal(false);
  protected readonly open = signal(false);
  protected readonly verdict = computed(() => scoreVerdict(this.score().number));
  protected readonly label = computed(() => {
    const number = this.score().number;
    return number === null
      ? 'New: not enough to score yet'
      : `Oggio score ${number}, ${this.verdict().verdict}`;
  });

  protected show() {
    this.opened.set(true);
    this.open.set(true);
  }
}
