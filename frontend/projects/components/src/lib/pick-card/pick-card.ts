import { Component, computed, input } from '@angular/core';
import { EventScore } from '../event-score/event-score';
import { PickArt } from '../pick-art/pick-art';
import { ListingSource } from '../listing-source/listing-source';
import type { Pick } from '@oggio/api';
import { eventLink } from '../event-link';
import { Destination } from '../destination';
import { uniqueId } from '../unique-id';
@Component({
  selector: 'og-pick-card',
  styleUrl: './pick-card.scss',
  imports: [Destination, EventScore, PickArt, ListingSource],
  templateUrl: './pick-card.html',
})
export class PickCard {
  readonly pick = input.required<Pick>();
  readonly reworded = input<string>();
  readonly summary = input(false);
  readonly strip = input(false);
  readonly action = input('See the listing');
  protected id = uniqueId();
  /** The event's own page. A pick with no event ID, such as a sample, has none (L2-300). */
  protected readonly page = computed(() => {
    const { title, venue, id } = this.pick();
    return eventLink(title, venue, id);
  });
}
