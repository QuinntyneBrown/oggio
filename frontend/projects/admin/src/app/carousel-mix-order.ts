import { Component, input } from '@angular/core';
import { Icon } from '@oggio/components';
import type { CarouselItem } from './carousels-api';

export const itemPills: Record<CarouselItem['kind'], string> = {
  event: 'Event',
  film: 'Film',
  restaurant: 'Restaurant',
};

/** What a carousel from tags or from a query shows, in the order families see it (L2-412, L2-413, L2-414). */
@Component({
  selector: 'og-carousel-mix-order',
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
      display: grid;
      flex: none;
      place-items: center;
      overflow: hidden;
      width: 4rem;
      aspect-ratio: 4 / 3;
      border-radius: var(--radius-lg);
      background: var(--soft);
      color: var(--muted);
    }
    .thumbnail img {
      width: 100%;
      height: 100%;
      object-fit: cover;
    }
    .about {
      flex: 1;
      min-width: 0;
    }
    small {
      display: block;
      color: var(--muted);
    }
    .pill {
      display: inline-block;
      margin-top: 0.25rem;
      padding: 0.125rem 0.5rem;
      border-radius: var(--radius-full);
      background: var(--soft);
      color: var(--ink);
      font: var(--caption);
      font-weight: 600;
    }
  `,
  template: `
    <section aria-labelledby="order-title">
      <h2 id="order-title">
        Order
        <span class="small muted">{{ items().length }} of {{ limit() }} · {{ from() }}</span>
      </h2>
      <p class="small muted">One of each in turn: an event, a film, a restaurant.</p>
      @if (items().length) {
        <ol aria-labelledby="order-title">
          @for (item of items(); track item.kind + item.id) {
            <li>
              <span class="number"><span class="sr-only">Position </span>{{ $index + 1 }}</span>
              <span class="thumbnail">
                @if (item.picture) {
                  <img [src]="item.picture" alt="" loading="lazy" />
                } @else {
                  <og-icon name="image-off" />
                }
              </span>
              <span class="about">
                <strong>{{ item.title }}</strong>
                <small>{{ item.line }}</small>
                <span class="pill">{{ pills[item.kind] }}</span>
              </span>
            </li>
          }
        </ol>
      }
    </section>
  `,
})
export class CarouselMixOrder {
  protected readonly pills = itemPills;
  readonly items = input.required<readonly CarouselItem[]>();
  readonly limit = input.required<number>();
  /** "from tags" or "from a query". */
  readonly from = input.required<string>();
}
