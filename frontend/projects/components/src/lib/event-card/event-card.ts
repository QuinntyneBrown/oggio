import { NotInterestedButton } from '../not-interested/not-interested';
import { Component, computed, input } from '@angular/core';
import type { Pick } from '@oggio/api';
import { eventLink } from '../event-link';
import { Destination } from '../destination';
import { ListingSource } from '../listing-source/listing-source';
import { EventScore } from '../event-score/event-score';

/** A pick in words alone, without a picture or a card of its own. It sits inside a panel. */
@Component({
  selector: 'og-event-card',
  imports: [NotInterestedButton, Destination, EventScore, ListingSource],
  host: { class: 'og-ui' },
  styleUrl: './event-card.scss',
  templateUrl: './event-card.html',
})
export class EventCard {
  readonly pick = input.required<Pick>();
  /** The event's own page (L2-300). */
  protected readonly page = computed(() => {
    const { title, venue, id } = this.pick();
    return eventLink(title, venue, id);
  });
}
