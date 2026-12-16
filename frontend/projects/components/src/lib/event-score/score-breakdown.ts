import { DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, input, model } from '@angular/core';
import type { PublicScore, ScoreBreakdown } from '@oggio/api';
import { Button } from '../button/button';
import { Dialog } from '../dialog/dialog';
import { ScoreMark } from '../score/score-mark';
import { scoreVerdict } from '../score/verdict';

/** What goes into a score: the verdict, the five weighted factors and why. */
@Component({
  selector: 'og-score-breakdown',
  imports: [Button, DatePipe, Dialog, ScoreMark],
  styleUrl: './score-breakdown.scss',
  templateUrl: './score-breakdown.html',
})
export class ScoreBreakdownDialog {
  readonly score = input.required<PublicScore>();
  readonly eventId = input<string>();
  readonly open = model(false);
  /** An event without an ID was never read by the engine, so there is nothing to ask for. */
  protected readonly breakdown = httpResource<ScoreBreakdown>(() => {
    const id = this.eventId();
    return id ? '/api/scores/' + encodeURIComponent(id) : undefined;
  });
  /** The stored breakdown once read, and what the card already shows until then. */
  protected readonly shown = computed(() =>
    this.breakdown.hasValue() ? this.breakdown.value() : this.score(),
  );
  protected readonly verdict = computed(() => scoreVerdict(this.shown().number));

  protected kind(rating: number) {
    return scoreVerdict(rating).kind;
  }
}
