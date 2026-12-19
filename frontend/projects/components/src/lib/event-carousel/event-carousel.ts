import { Component, computed, input, output } from '@angular/core';
import type { TodayCarousel } from '@oggio/api';
import { CarouselCard } from '../carousel-card/carousel-card';
import { CarouselFilm } from '../carousel-card/carousel-film';
import { CarouselPlace } from '../carousel-card/carousel-place';
import { Destination } from '../destination';
import { Icon } from '../icon/icon';
import { carouselKey, inTurn } from './in-turn';
import { ScrollRow } from '../scroll-row';
import { uniqueId } from '../unique-id';

/**
 * A titled row of cards that scrolls sideways. Nothing moves by itself. A carousel may also hold
 * films and places to eat, drawn in turn with its events (L2-414).
 */
@Component({
  selector: 'og-event-carousel',
  imports: [CarouselCard, CarouselFilm, CarouselPlace, Destination, Icon, ScrollRow],
  host: { class: 'og-ui', '[class.wide]': "carousel().size === 'wide'" },
  styleUrl: './event-carousel.scss',
  templateUrl: './event-carousel.html',
})
export class EventCarousel {
  readonly carousel = input.required<TodayCarousel>();
  readonly showDates = input(false);
  readonly today = input.required<string>();
  /** Where each event's Share button goes. */
  readonly share = input<(id: string) => string | null>(() => null);
  /** Its own page is being opened. */
  readonly opened = output<void>();
  protected readonly id = uniqueId();
  /** One of each in turn: an event, a film, a place to eat. */
  protected readonly items = computed(() => {
    const { events, films, restaurants } = this.carousel();
    return inTurn(events, films, restaurants);
  });
  protected readonly key = carouselKey;
  protected readonly more = computed(() => this.carousel().count > this.items().length);
  protected readonly page = computed(() => '/today/carousels/' + this.carousel().slug);
}
