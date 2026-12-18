import { Component, computed, input, output } from '@angular/core';
import type { TodayCarousel } from '@oggio/api';
import { CarouselCard } from '../carousel-card/carousel-card';
import { Destination } from '../destination';
import { Icon } from '../icon/icon';
import { ScrollRow } from '../scroll-row';
import { uniqueId } from '../unique-id';

/** A titled row of event cards that scrolls sideways. Nothing moves by itself. */
@Component({
  selector: 'og-event-carousel',
  imports: [CarouselCard, Destination, Icon, ScrollRow],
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
  protected readonly more = computed(() => this.carousel().count > this.carousel().events.length);
  protected readonly page = computed(() => '/today/carousels/' + this.carousel().slug);
}
