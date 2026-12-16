import { Component, input } from '@angular/core';
import { EventScore } from '../event-score/event-score';
import { PickArt } from '../pick-art/pick-art';
import { ListingSource } from '../listing-source/listing-source';
import type { Pick } from '@oggio/api';
import { uniqueId } from '../unique-id';
@Component({
  selector: 'og-pick-card',
  styleUrl: './pick-card.scss',
  imports: [EventScore, PickArt, ListingSource],
  templateUrl: './pick-card.html',
})
export class PickCard {
  readonly pick = input.required<Pick>();
  readonly reworded = input<string>();
  readonly summary = input(false);
  readonly strip = input(false);
  readonly action = input('See the listing');
  protected id = uniqueId();
}
