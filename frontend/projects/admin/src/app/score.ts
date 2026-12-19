import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  resource,
  signal,
  viewChild,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { EventsReturn } from './events-return';
import {
  Alert,
  Button,
  Dialog,
  Icon,
  PageHeading,
  ScoreMark,
  scoreVerdict,
  Skeleton,
} from '@oggio/components';
import { AdminApi } from './admin-api';
import { EventTabs } from './event-tabs';
import { Feedback } from './feedback';
import { ScoreOverride } from './score-override';
import type { ScoreEntry, ScorePage } from './models';
import { scoreTime } from './score-time';

@Component({
  selector: 'og-score',
  imports: [
    Alert,
    Button,
    Dialog,
    EventTabs,
    Feedback,
    Icon,
    PageHeading,
    RouterLink,
    ScoreMark,
    ScoreOverride,
    Skeleton,
  ],
  templateUrl: './score.html',
  styleUrl: './score.scss',
})
export class Score {
  readonly id = input.required<string>();
  private readonly returns = inject(EventsReturn);
  /** The Events list as it was left, or the plain list (L2-402). */
  protected readonly back = computed(() => this.returns.link(this.id()));
  private readonly api = inject(AdminApi);
  private readonly injector = inject(Injector);
  private readonly feedback = viewChild.required(Feedback);
  private readonly rescoreButton = viewChild<Button>('again');
  private readonly changeButton = viewChild<Button>('change');
  protected readonly overriding = signal(false);
  protected readonly reverting = signal(false);
  protected readonly deciding = signal(false);
  protected readonly revertFailed = signal(false);
  private readonly heading = viewChild<ElementRef<HTMLElement>>('title');
  protected readonly source = resource({
    params: () => this.id(),
    loader: ({ params }) => this.api.score(params),
  });
  protected readonly page = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  protected readonly missing = computed(() => {
    const error = this.source.error();
    const cause = error?.cause ?? error;
    return cause instanceof HttpErrorResponse && cause.status === 404;
  });
  protected readonly busy = signal(false);
  protected readonly time = scoreTime;
  protected readonly verdict = computed(() => scoreVerdict(this.page()?.number ?? null).verdict);

  protected retry() {
    this.source.reload();
  }

  protected entry(item: ScoreEntry) {
    const number = item.number ?? 'New';
    switch (item.kind) {
      case 'first':
        return `First scored ${number}`;
      case 'held':
        return `Engine proposed ${number}; held at ${item.from}`;
      case 'cleared':
        return `Hold on ${item.from} cleared`;
      case 'override':
        return `${item.actor} set ${number}`;
      case 'revert':
        return `${item.actor} went back to the engine’s ${number}`;
      case 'accepted':
        return `${item.actor} accepted ${number}`;
      default:
        return item.number === null ? 'Not enough sources' : `Engine scored ${number}`;
    }
  }

  protected async rescore() {
    if (this.busy()) return;
    const id = this.id();
    this.busy.set(true);
    try {
      const { outcome, page } = await this.api.rescore(id);
      if (id !== this.id()) return;
      this.source.set(page);
      this.feedback().show(outcomeMessage(outcome, page));
    } catch {
      if (id === this.id())
        this.feedback().error('Couldn’t re-score. The live score has not changed.', 'Retry', () =>
          this.rescore(),
        );
    } finally {
      this.busy.set(false);
      // The button could not hold focus while it was disabled.
      afterNextRender(
        () => {
          if (document.activeElement === document.body) this.rescoreButton()?.focus();
        },
        { injector: this.injector },
      );
    }
  }

  protected overridden(page: ScorePage) {
    this.show(page, 'Score overridden. Families see it with “Reviewed by Oggio”.');
  }

  /** Someone else decided first. Their decision stands, and the page shows it. */
  protected conflict() {
    this.source.reload();
    this.feedback().error('This score changed while you were deciding. Here is the latest.');
  }

  protected askRevert() {
    this.revertFailed.set(false);
    this.reverting.set(true);
  }

  protected async decide(decision: 'revert' | 'accept') {
    const page = this.page();
    if (!page || this.deciding()) return;
    this.deciding.set(true);
    this.revertFailed.set(false);
    try {
      const next = await this.api.decide(page.event.id, decision, page.version);
      this.reverting.set(false);
      this.show(
        next,
        decision === 'revert' ? 'Back to the engine’s score.' : 'New score accepted and live.',
      );
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 409) {
        this.reverting.set(false);
        this.conflict();
      } else if (decision === 'revert') this.revertFailed.set(true);
      else this.feedback().error('Couldn’t accept the new score. Please try again.');
    } finally {
      this.deciding.set(false);
    }
  }

  private show(page: ScorePage, message: string) {
    this.source.set(page);
    this.feedback().show(message);
    // The action that was used may have gone with the change. A closing dialog returns focus
    // as it closes, so look once that has happened.
    afterNextRender(
      () =>
        setTimeout(() => {
          if (document.activeElement === document.body) this.focusLost();
        }),
      { injector: this.injector },
    );
  }

  protected focusLost() {
    const button = this.changeButton() ?? this.rescoreButton();
    if (button) button.focus();
    else this.heading()?.nativeElement.focus();
  }
}

function outcomeMessage(outcome: 'unchanged' | 'scored' | 'held', page: ScorePage) {
  if (outcome === 'held')
    return `Re-scored. A change from ${page.number} to ${page.proposed} is waiting for review.`;
  if (outcome === 'unchanged') return 'Re-scored. No change.';
  return `Re-scored. The score is now ${page.number ?? 'New'}.`;
}
