import { NotInterestedButton } from '../not-interested/not-interested';
import { Component, ElementRef, input, output, viewChildren } from '@angular/core';
import { EventScore } from '../event-score/event-score';
import { ConfidenceMeter } from '../confidence-meter/confidence-meter';
import { Icon } from '../icon/icon';
import { Skeleton } from '../skeleton/skeleton';
import type { DayPreview } from '../confidence-meter/confidence-meter';

/** A card for each day, in order. The first day leads the list, and a day with nothing on keeps its place. */
@Component({
  styleUrl: './day-list.scss',
  selector: 'og-day-list',
  host: { class: 'og-ui' },
  imports: [NotInterestedButton, EventScore, ConfidenceMeter, Icon, Skeleton],
  templateUrl: './day-list.html',
})
export class DayList {
  readonly browse = output<string>();
  readonly days = input<readonly DayPreview[]>([]);
  readonly emptyText = input('A day at home');
  /** Draw seven blank cards in place of the days. */
  readonly loading = input(false);
  protected readonly blanks = Array.from({ length: 7 });
  private readonly more = viewChildren<ElementRef<HTMLButtonElement>>('more');

  /** Return to a day's "View outings" button. False when that day has none. */
  focusDay(isoDate: string) {
    const button = this.more().find(({ nativeElement: el }) => el.dataset['date'] === isoDate);
    button?.nativeElement.focus();
    return !!button;
  }
}
