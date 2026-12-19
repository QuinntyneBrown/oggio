import { Component, computed, input, output } from '@angular/core';
import { Alert, Button, Dialog } from '@oggio/components';
import { fromCollections, rules, signals, type CarouselRow } from './carousels-api';

/** What the admin is about to publish or delete, as the list holds it now. */
export interface Question {
  action: 'publish' | 'delete';
  row: Pick<
    CarouselRow,
    'kind' | 'title' | 'rule' | 'signal' | 'eventCount' | 'collections' | 'tags'
  >;
  position: number;
  total: number;
  unfiltered?: boolean;
}

export function visibilityMessage(unfiltered?: boolean) {
  return unfiltered
    ? 'All published matches appear on Today.'
    : 'Families see it when at least 3 events qualify for their household.';
}

@Component({
  imports: [Alert, Button, Dialog],
  selector: 'og-carousel-confirm',
  template: `
    <og-dialog
      [heading]="heading()"
      [confirmation]="true"
      [busy]="busy()"
      [open]="!!question()"
      (openChange)="cancelled.emit()"
    >
      <p>{{ body() }}</p>
      @if (error()) {
        <og-alert tone="danger">{{ error() }}</og-alert>
      }
      <og-button actions variant="ghost" [disabled]="busy()" (activated)="cancelled.emit()">{{
        deleting() ? 'Keep it' : 'Cancel'
      }}</og-button>
      <og-button
        actions
        [variant]="deleting() ? 'danger' : 'primary'"
        [loading]="busy()"
        (activated)="confirmed.emit()"
        >{{ error() ? 'Retry' : deleting() ? 'Delete carousel' : 'Put it live' }}</og-button
      >
    </og-dialog>
  `,
})
export class CarouselConfirm {
  readonly question = input<Question | null>(null);
  readonly busy = input(false);
  readonly error = input('');
  readonly confirmed = output<void>();
  readonly cancelled = output<void>();
  protected readonly deleting = computed(() => this.question()?.action === 'delete');
  protected readonly heading = computed(() => {
    const title = this.question()?.row.title ?? '';
    return this.deleting() ? `Delete “${title}”?` : `Put “${title}” live?`;
  });
  protected readonly body = computed(() => {
    const question = this.question();
    if (!question) return '';
    const { row, position, total } = question;
    const chosen = row.eventCount === 1 ? 'event' : 'events';
    if (question.action === 'delete')
      return (
        (row.kind === 'editorial' && row.eventCount
          ? `${row.title} and its ${row.eventCount} chosen ${chosen} come off Today.`
          : `${row.title} comes off Today.`) + ' The events themselves stay.'
      );
    const fill = row.rule
      ? `the rule “${rules[row.rule]}”`
      : row.signal
        ? `the signal “${signals[row.signal]}”`
        : row.kind === 'collections'
          ? 'events ' + fromCollections(row.collections ?? 0).toLowerCase()
          : row.kind === 'tags'
            ? row.tags?.length === 1
              ? `what carries the tag “${row.tags[0]}”`
              : `what carries its ${row.tags?.length ?? 0} tags`
            : row.kind === 'query'
              ? 'what its query finds'
              : `${row.eventCount} hand-picked ${chosen}`;
    return (
      `${row.title} joins Today at position ${position} of ${total}, with ${fill}. ` +
      visibilityMessage(question.unfiltered)
    );
  });
}
