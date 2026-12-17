import { Component, input } from '@angular/core';
import { Icon, ScoreBadge } from '@oggio/components';
import type { PickedEvent } from './carousels-api';

/** An event as a row: its picture, what and where it is, anything said about it, and its score. */
@Component({
  imports: [Icon, ScoreBadge],
  selector: 'og-carousel-event',
  styles: `
    :host {
      display: flex;
      /* On a phone the buttons after it take a line of their own, so a name keeps its words whole. */
      flex: 1 1 15rem;
      align-items: center;
      gap: 0.75rem;
      min-width: 0;
      overflow-wrap: anywhere;
    }
    .thumbnail {
      width: 4rem;
      height: 3rem;
    }
    .about {
      flex: 1;
      min-width: 0;
    }
    .about > .small {
      display: block;
    }
    og-score-badge {
      flex: none;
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
    <span class="about">
      <strong>{{ item.title }}</strong>
      <span class="small muted">{{ item.day }} · {{ item.venue }}</span>
      <ng-content />
    </span>
    <og-score-badge size="sm" [score]="item.score" />
  `,
})
export class CarouselEvent {
  readonly event = input.required<PickedEvent>();
}
