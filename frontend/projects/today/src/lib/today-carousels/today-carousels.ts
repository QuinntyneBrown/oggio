import { Component, computed, effect, inject, input, untracked } from '@angular/core';
import { OutingsClient, type Day, type Pick } from '@oggio/api';
import {
  Announcement,
  Button,
  Destination,
  EventCarousel,
  licenceSources,
  ListingSource,
  Skeleton,
} from '@oggio/components';

/** Everything else on today: the rows under the picks, loaded after them. */
@Component({
  selector: 'og-today-carousels',
  imports: [Announcement, Button, Destination, EventCarousel, ListingSource, Skeleton],
  styleUrl: './today-carousels.scss',
  templateUrl: './today-carousels.html',
})
export class TodayCarousels {
  readonly day = input.required<Day>();
  protected readonly source = inject(OutingsClient).carousels();
  protected readonly rows = computed(() =>
    this.source.hasValue() ? this.source.value().carousels : [],
  );
  protected readonly summary = computed(() => {
    if (!this.rows().length) return '';
    const total = this.source.value()!.total;
    const { travelLimit, travelMode } = this.day();
    const range = travelLimit ? ` within a ${travelLimit}-minute ${travelMode}` : ' nearby';
    return `${total} more ${total === 1 ? 'event' : 'events'}${range}`;
  });
  /** One line for each source that asks for credit, however many rows use it. */
  protected readonly licences = computed(() =>
    licenceSources(this.rows().flatMap((row) => row.events)).map(
      (item) => ({ ...item, verifiedToday: false }) as unknown as Pick,
    ),
  );

  constructor() {
    let first = true;
    // Fresh picks can change what else qualifies. The rows stay up while it is read again.
    effect(() => {
      this.day();
      if (!first) untracked(() => this.source.reload());
      first = false;
    });
  }
}
