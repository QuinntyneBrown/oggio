import { Component, input } from '@angular/core';
import type { Pick } from '@oggio/api';
import { ListingSource } from '../listing-source/listing-source';
import { Card } from '../card/card';
@Component({
  selector: 'og-event-card',
  imports: [Card, ListingSource],
  styleUrl: './event-card.scss',
  templateUrl: './event-card.html',
})
export class EventCard {
  readonly pick = input.required<Pick>();
}
