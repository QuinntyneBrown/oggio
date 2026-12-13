import { Destination } from '../destination';
import { Component, input } from '@angular/core';
import { PickArt } from '../pick-art/pick-art';
import { Icon } from '../icon/icon';

@Component({
  styleUrl: './next-card.scss',
  selector: 'og-next-card',
  host: { class: 'og-ui' },
  imports: [Destination, PickArt, Icon],
  templateUrl: './next-card.html',
})
export class NextCard {
  readonly imagePath = input<string | null>();
  readonly kicker = input('Tomorrow');
  readonly title = input.required<string>();
  readonly reason = input('');
  readonly href = input.required<string>();
}
