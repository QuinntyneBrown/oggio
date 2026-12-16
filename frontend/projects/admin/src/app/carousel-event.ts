import { Component, input } from '@angular/core';
import { Icon } from '@oggio/components';
import type { PickedEvent } from './carousels-api';

@Component({
  imports: [Icon],
  selector: 'og-carousel-event',
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      min-width: 0;
      overflow-wrap: anywhere;
    }
    .thumbnail {
      width: 3.5rem;
      aspect-ratio: 1;
    }
    .small {
      display: block;
    }
  `,
  template: `
    @let item = event();
    <span class="thumbnail">
      @if (item.photo) {
        <img [src]="item.photo" alt="" loading="lazy" />
      } @else {
        <og-icon name="image-off" />
      }
    </span>
    <span>
      <strong>{{ item.title }}</strong>
      <span class="small muted">{{ item.day }} · {{ item.venue }}</span>
      <span class="small">{{ item.score === null ? 'New' : 'Oggio score ' + item.score }}</span>
    </span>
  `,
})
export class CarouselEvent {
  readonly event = input.required<PickedEvent>();
}
