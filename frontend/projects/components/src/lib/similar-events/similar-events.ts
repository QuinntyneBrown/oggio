import { Component, computed, ElementRef, input, output, viewChild } from '@angular/core';
import { Button } from '../button/button';
import { Icon } from '../icon/icon';
import { ScrollRow } from '../scroll-row';
import { SimilarCard, type SimilarEventCard } from '../similar-card/similar-card';
import { Skeleton } from '../skeleton/skeleton';
import { uniqueId } from '../unique-id';

/**
 * "You may also like": events like the one on the page, in the order given (L2-320). It also shows that they are
 * loading or could not load, and is left out with fewer than three (L2-321).
 */
@Component({
  selector: 'og-similar-events',
  imports: [Button, Icon, ScrollRow, SimilarCard, Skeleton],
  host: { class: 'og-ui' },
  styleUrl: './similar-events.scss',
  templateUrl: './similar-events.html',
})
export class SimilarEvents {
  static readonly fewest = 3;
  readonly events = input<readonly SimilarEventCard[]>([]);
  readonly loading = input(false);
  readonly failed = input(false);
  /** The events were chosen for this household, which can hide each one. */
  readonly personal = input(false);
  readonly retry = output<void>();
  protected readonly id = uniqueId();
  protected readonly blank = [1, 2, 3, 4, 5];
  protected readonly state = computed(() =>
    this.failed()
      ? 'failed'
      : this.loading()
        ? 'loading'
        : this.events().length >= SimilarEvents.fewest
          ? 'ready'
          : 'none',
  );
  protected readonly row = viewChild(ScrollRow);
  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');

  protected again() {
    // The button is about to go. The heading keeps focus in the section.
    this.heading()?.nativeElement.focus({ preventScroll: true });
    this.retry.emit();
  }
}
