import { NotInterestedButton } from '../not-interested/not-interested';
import { Component, computed, input } from '@angular/core';
import type { Pick } from '@oggio/api';
import { eventLink } from '../event-link';
import { Destination } from '../destination';
import { ListingSource } from '../listing-source/listing-source';
import { PickCard } from '../pick-card/pick-card';
import { Card } from '../card/card';
import { EventScore } from '../event-score/event-score';
@Component({
  selector: 'og-event-card',
  imports: [NotInterestedButton, Card, Destination, EventScore, ListingSource, PickCard],
  styleUrl: './event-card.scss',
  templateUrl: './event-card.html',
})
export class EventCard {
  readonly variant = input<'forecast' | 'lead' | 'compact'>('forecast');
  readonly reworded = input<string>();
  readonly pick = input.required<Pick>();
  /** The event's own page (L2-300). */
  protected readonly page = computed(() => {
    const { title, venue, id } = this.pick();
    return eventLink(title, venue, id);
  });
}
