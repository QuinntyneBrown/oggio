import { Component, input } from '@angular/core';
import type { Pick } from '@oggio/api';
import { ListingSource } from '../listing-source/listing-source';
import { PickArt } from '../pick-art/pick-art';
import { Card } from '../card/card';
@Component({
  selector: 'og-event-card',
  imports: [Card, ListingSource, PickArt],
  styleUrl: './event-card.scss',
  templateUrl: './event-card.html',
})
export class EventCard {
  readonly variant = input<'forecast' | 'lead' | 'compact'>('forecast');
  readonly reworded = input<string>();
  readonly pick = input.required<Pick>();
}
