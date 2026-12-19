import { Component, computed, input, linkedSignal } from '@angular/core';
import type { CarouselRestaurant } from '@oggio/api';
import { Destination } from '../destination';
import { Landscape } from '../landscape/landscape';

/**
 * A place to eat in a carousel (L2-414 criterion 9). The whole card is one link to the restaurant's
 * page. It has no Share and no Not interested.
 */
@Component({
  selector: 'og-carousel-place',
  imports: [Destination, Landscape],
  styleUrl: './carousel-source.scss',
  template: `
    @let item = restaurant();
    <a class="card" [ogDestination]="'/r/' + item.slug">
      <span class="sr-only">{{ name() }}</span>
      <span class="visual" aria-hidden="true">
        <span class="art">
          @if (cover(); as path) {
            <img [src]="path" alt="" loading="lazy" decoding="async" (error)="cover.set('')" />
          } @else {
            <og-landscape />
          }
          <span class="label">Place to eat</span>
        </span>
        <span class="meta">{{ item.openNow ? 'Open now' : 'Closed now' }}</span>
        <span class="title">{{ item.name }}</span>
        <span class="where">{{ item.cuisine }}{{ dollars() ? ' · ' + dollars() : '' }}</span>
      </span>
    </a>
  `,
})
export class CarouselPlace {
  readonly restaurant = input.required<CarouselRestaurant>();
  protected readonly cover = linkedSignal(() => this.restaurant().cover?.src ?? '');
  /** "$" to "$$$$", as the Restaurants page writes it; '' when unknown. */
  protected readonly dollars = computed(() => '$'.repeat(this.restaurant().priceRange ?? 0));
  protected readonly name = computed(() => {
    const { name, openNow, cuisine, priceRange } = this.restaurant();
    return [
      name,
      'restaurant',
      openNow ? 'open now' : 'closed now',
      cuisine,
      priceRange ? `price ${priceRange} of 4` : '',
    ]
      .filter(Boolean)
      .join(', ');
  });
}
