import { Component, input } from '@angular/core';
import { Illustration } from '../illustration/illustration';
import { Icon } from '../icon/icon';

@Component({
  selector: 'og-next-card',
  host: { class: 'og-ui' },
  imports: [Illustration, Icon],
  templateUrl: './next-card.html',
})
export class NextCard {
  readonly kicker = input('Tomorrow');
  readonly title = input.required<string>();
  readonly reason = input('');
  readonly href = input.required<string>();
}
