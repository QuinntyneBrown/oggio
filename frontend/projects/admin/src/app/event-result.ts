import { Component, input } from '@angular/core';
import { Icon, ScoreBadge } from '@oggio/components';
import type { PickedEvent } from './carousels-api';

/**
 * One event in the picker, after its box. Its parts are cells of the row: a table from XL,
 * and below that one line of facts under the name.
 */
@Component({
  selector: 'og-event-result',
  imports: [Icon, ScoreBadge],
  template: `
    @let item = event();
    @let facts = item.facts;
    <span class="photo" [class.dim]="blocked()">
      @if (item.photo) {
        <img [src]="item.photo" alt="" loading="lazy" />
      } @else {
        <og-icon name="image-off" />
      }
    </span>
    <span class="description">
      <strong [class.muted]="blocked()">{{ item.title }}</strong>
      <span class="place">{{ item.venue }}</span>
      <span class="facts">
        <span class="when"
          ><og-icon name="clock" /><span>{{ item.day }}</span> <span class="gap">· </span
          ><span class="muted">{{ item.time }}</span></span
        >
        <span class="cell">
          @if (facts) {
            <og-icon name="car" />{{
              facts.driveMinutes === null ? 'Unknown' : facts.driveMinutes + ' min'
            }}<span class="word"> {{ facts.driveMinutes === null ? 'travel' : 'drive' }}</span>
          }
        </span>
        <span class="cell">
          @if (facts) {
            <span class="word">Ages </span
            >{{ facts.minAge === null ? 'Unknown' : facts.minAge + '–' + facts.maxAge }}
          }
        </span>
        <span class="cell">{{ item.cost }}</span>
        <span class="cell">{{
          facts ? facts.category || facts.activity.join(', ') || 'Uncategorised' : ''
        }}</span>
        <span class="cell"><og-score-badge size="sm" [score]="item.score" /></span>
      </span>
      <span class="notes"><ng-content /></span>
    </span>
  `,
  styles: `
    :host,
    .when {
      display: contents;
    }
    .photo {
      display: grid;
      place-items: center;
      width: 100%;
      aspect-ratio: 4 / 3;
      border-radius: 0.5rem;
      overflow: hidden;
      background: var(--soft);
      color: var(--muted);
    }
    .photo.dim {
      opacity: 0.5;
    }
    .description {
      display: grid;
      min-width: 0;
      font: 400 0.875rem/1.4 var(--sans);
    }
    strong {
      font-size: 0.9375rem;
      overflow-wrap: anywhere;
    }
    .place {
      color: var(--muted);
    }
    .facts {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.125rem 0.75rem;
      margin-top: 0.25rem;
      font-size: 0.8125rem;
      color: var(--muted);
      --icon-size: 0.875rem;
    }
    .when,
    .cell {
      display: inline-flex;
      align-items: center;
      gap: 0.25rem;
      min-width: 0;
      overflow-wrap: anywhere;
    }
    .when {
      flex-wrap: wrap;
    }
    .cell:empty {
      display: none;
    }
    .notes {
      display: flex;
      flex-wrap: wrap;
      gap: 0.25rem 0.5rem;
      margin-top: 0.25rem;
    }
    .notes:empty {
      display: none;
    }
    @media (min-width: 75rem) {
      .description,
      .facts {
        display: contents;
      }
      .description > strong {
        grid-area: 1 / 3;
        align-self: end;
      }
      .place {
        grid-area: 2 / 3;
        align-self: start;
      }
      .description > :is(strong, .place) {
        overflow: hidden;
        text-overflow: ellipsis;
        white-space: nowrap;
      }
      .photo {
        grid-row: 1 / 3;
      }
      .when,
      .cell {
        grid-row: 1 / 3;
        align-self: center;
        font-size: 0.875rem;
      }
      .when {
        display: grid;
        gap: 0;
        font-weight: 500;
      }
      .when .muted {
        font-weight: 400;
      }
      .when og-icon,
      .cell og-icon,
      .gap {
        display: none;
      }
      .cell:empty {
        display: block;
      }
      // The column says what the number is, and a screen reader still hears it here.
      .word {
        position: absolute;
        width: 1px;
        height: 1px;
        overflow: hidden;
        clip-path: inset(50%);
        white-space: nowrap;
      }
      .notes {
        grid-area: 3 / 3 / auto / -1;
      }
    }
  `,
})
export class EventResult {
  readonly event = input.required<PickedEvent>();
  /** It cannot be chosen here, so it steps back. */
  readonly blocked = input(false);
}
