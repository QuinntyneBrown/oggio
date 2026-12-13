import { Component, input } from '@angular/core';
import type { Pick } from '@oggio/api';
import { Card } from '../card/card';
@Component({
  selector: 'og-event-card',
  imports: [Card],
  styleUrl: './event-card.scss',
  templateUrl: './event-card.html',
})
export class EventCard {
  readonly pick = input.required<Pick>();
}
