import { Component, input } from '@angular/core';
import { Icon } from '@oggio/components';
import type { PickedEvent } from './carousels-api';

/** The events a carousel from collections shows, as families would see them (L2-331 criterion 8). */
@Component({
  selector: 'og-carousel-order',
  imports: [Icon],
  styles: `
    :host {
      display: block;
    }
    ol {
      margin: 0.5rem 0 0;
      padding: 0;
      border-top: var(--admin-line);
      list-style: none;
    }
    li {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 0.75rem 0;
      border-bottom: var(--admin-line);
      overflow-wrap: anywhere;
    }
    .number {
      display: grid;
      flex: none;
      place-items: center;
      width: 2.5rem;
      height: 2.5rem;
      border-radius: var(--radius-full);
      background: var(--soft);
      font-weight: 600;
    }
    .thumbnail {
      flex: none;
      width: 4rem;
      aspect-ratio: 4 / 3;
    }
    small {
      display: block;
      color: var(--muted);
    }
  `,
  template: `
    <section aria-labelledby="order-title">
      <h2 id="order-title">
        Order
        <span class="small muted"
          >{{ events().length }}{{ limit() === null ? '' : ' of ' + limit() }} · from
          collections</span
        >
      </h2>
      <p class="small muted">
        The order comes from the collections and updates as their events change.
      </p>
      @if (events().length) {
        <ol aria-labelledby="order-title">
          @for (event of events(); track event.id) {
            <li>
              <span class="number"><span class="sr-only">Position </span>{{ $index + 1 }}</span>
              <span class="thumbnail">
                @if (event.photo) {
                  <img [src]="event.photo" alt="" loading="lazy" />
                } @else {
                  <og-icon name="image-off" />
                }
              </span>
              <span>
                <strong>{{ event.title }}</strong>
                <small>{{ event.day }} · {{ event.time }} · {{ event.venue }}</small>
                <small>From {{ from()[event.id] }}</small>
              </span>
            </li>
          }
        </ol>
      }
    </section>
  `,
})
export class CarouselOrder {
  readonly events = input.required<readonly PickedEvent[]>();
  readonly limit = input.required<number | null>();
  /** The collection each event came from, by event ID. */
  readonly from = input.required<Record<string, string>>();
}
