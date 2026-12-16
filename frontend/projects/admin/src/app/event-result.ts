import { Component, input } from '@angular/core';
import { Icon, ScoreBadge } from '@oggio/components';
import type { PickedEvent } from './carousels-api';

@Component({
  selector: 'og-event-result',
  imports: [Icon, ScoreBadge],
  template: `
    @let item = event();
    @let facts = item.facts;
    <span class="thumbnail">
      @if (item.photo) {
        <img [src]="item.photo" alt="" loading="lazy" />
      } @else {
        <og-icon name="image-off" />
      }
    </span>
    <span class="description">
      <span class="line"
        ><strong>{{ item.title }}</strong
        ><og-score-badge size="sm" [score]="item.score"
      /></span>
      <span class="small muted">{{ item.venue }} · {{ item.day }} · {{ item.time }}</span>
      @if (facts) {
        <span class="small details">
          <span>{{
            facts.driveMinutes === null ? 'Travel unknown' : facts.driveMinutes + ' min drive'
          }}</span>
          <span>{{
            facts.minAge === null ? 'Ages unknown' : 'Ages ' + facts.minAge + '–' + facts.maxAge
          }}</span>
          <span>{{ item.cost }}{{ facts.price ? ' CAD' : '' }}</span>
          <span>{{ facts.category || facts.activity.join(', ') || 'Uncategorised' }}</span>
        </span>
        @if (!home() && facts.reason) {
          <span class="small muted">{{ facts.reason }}</span>
        }
      }
      <ng-content />
    </span>
  `,
  styles: `
    :host,
    .line,
    .details {
      display: flex;
      align-items: center;
      gap: 0.25rem 0.75rem;
      min-width: 0;
    }
    :host {
      flex: 1;
    }
    .line,
    .details {
      flex-wrap: wrap;
    }
    .line {
      justify-content: space-between;
    }
    .thumbnail {
      width: 3.5rem;
      height: 3.5rem;
    }
    .description {
      display: grid;
      gap: 0.15rem;
      flex: 1;
      min-width: 0;
    }
    @media (max-width: 35.99rem) {
      :host {
        align-items: start;
        flex-wrap: wrap;
      }
      .description {
        flex-basis: 10rem;
      }
    }
  `,
})
export class EventResult {
  readonly event = input.required<PickedEvent>();
  readonly home = input.required<boolean>();
}
