import {
  afterRenderEffect,
  Component,
  computed,
  ElementRef,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import type { TodayCarousel } from '@oggio/api';
import { CarouselCard } from '../carousel-card/carousel-card';
import { Destination } from '../destination';
import { Icon } from '../icon/icon';
import { uniqueId } from '../unique-id';

/** A titled row of event cards that scrolls sideways. Nothing moves by itself. */
@Component({
  selector: 'og-event-carousel',
  imports: [CarouselCard, Destination, Icon],
  host: { class: 'og-ui', '[class.wide]': "carousel().size === 'wide'" },
  styleUrl: './event-carousel.scss',
  templateUrl: './event-carousel.html',
})
export class EventCarousel {
  readonly carousel = input.required<TodayCarousel>();
  readonly today = input.required<string>();
  /** Where each event's Share button goes. */
  readonly share = input<(id: string) => string | null>(() => null);
  /** Its own page is being opened. */
  readonly opened = output<void>();
  protected readonly id = uniqueId();
  private readonly track = viewChild.required<ElementRef<HTMLElement>>('track');
  protected readonly atStart = signal(true);
  protected readonly atEnd = signal(false);
  protected readonly more = computed(() => this.carousel().count > this.carousel().events.length);
  protected readonly page = computed(() => '/today/carousels/' + this.carousel().slug);

  constructor() {
    // The ends move when the cards or the width change.
    afterRenderEffect((cleanup) => {
      this.carousel();
      this.measure();
      if (typeof ResizeObserver === 'undefined') return;
      const watch = new ResizeObserver(() => this.measure());
      watch.observe(this.track().nativeElement);
      cleanup(() => watch.disconnect());
    });
  }

  protected measure() {
    const { scrollLeft, clientWidth, scrollWidth } = this.track().nativeElement;
    this.atStart.set(scrollLeft <= 1);
    this.atEnd.set(scrollLeft + clientWidth >= scrollWidth - 1);
  }

  protected move(direction: -1 | 1) {
    const track = this.track().nativeElement;
    const still = matchMedia('(prefers-reduced-motion: reduce)').matches;
    track.scrollBy({
      left: direction * 0.8 * track.clientWidth,
      behavior: still ? 'instant' : 'smooth',
    });
  }

  protected reveal(event: FocusEvent) {
    (event.currentTarget as HTMLElement).scrollIntoView({
      block: 'nearest',
      inline: 'nearest',
      behavior: 'instant',
    });
  }
}
