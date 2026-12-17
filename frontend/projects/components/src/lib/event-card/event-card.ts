import { NotInterestedButton } from '../not-interested/not-interested';
import { Component, input } from '@angular/core';
import type { Pick } from '@oggio/api';
import { ListingSource } from '../listing-source/listing-source';
import { PickCard } from '../pick-card/pick-card';
import { Card } from '../card/card';
import { EventScore } from '../event-score/event-score';
@Component({
  selector: 'og-event-card',
  imports: [NotInterestedButton, Card, EventScore, ListingSource, PickCard],
  styleUrl: './event-card.scss',
  templateUrl: './event-card.html',
})
export class EventCard {
  readonly variant = input<'forecast' | 'lead' | 'compact'>('forecast');
  readonly reworded = input<string>();
  readonly pick = input.required<Pick>();
}
