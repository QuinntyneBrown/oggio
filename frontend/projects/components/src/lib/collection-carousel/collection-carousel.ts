import { Component, computed, input, signal, viewChild } from '@angular/core';
import type { CollectionEvent } from '../collection-page/collection';
import { Destination } from '../destination';
import { Icon } from '../icon/icon';
import { Landscape } from '../landscape/landscape';
import { ScrollRow } from '../scroll-row';
import { Skeleton } from '../skeleton/skeleton';
import { uniqueId } from '../unique-id';

/**
 * A row of a collection's events (L2-332 criterion 5). Each card is one link to the event's page, with the
 * organiser's listing beside it (L2-300). Without events it is the placeholder of a row that is loading.
 */
@Component({
  selector: 'og-collection-carousel',
  imports: [Destination, Icon, Landscape, ScrollRow, Skeleton],
  host: { class: 'og-ui' },
  styleUrl: './collection-carousel.scss',
  templateUrl: './collection-carousel.html',
})
export class CollectionCarousel {
  readonly heading = input('');
  readonly events = input<readonly CollectionEvent[]>();
  protected readonly id = uniqueId();
  protected readonly blank = [1, 2, 3, 4, 5];
  protected readonly row = viewChild(ScrollRow);
  protected readonly unit = computed(() => (this.events()?.length === 1 ? 'event' : 'events'));
  /** Pictures that did not load give way to the drawing. */
  protected readonly broken = signal<ReadonlySet<string>>(new Set());

  protected lose(id: string) {
    this.broken.update((ids) => new Set(ids).add(id));
  }
}
