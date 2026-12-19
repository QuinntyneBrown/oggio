import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, input, linkedSignal } from '@angular/core';
import type { CarouselEvent } from '@oggio/api';
import { eventLink } from '../event-link';
import { Destination } from '../destination';
import { ShareLink } from '../share-link/share-link';
import { Landscape } from '../landscape/landscape';
import { NOT_INTERESTED, NotInterestedButton } from '../not-interested/not-interested';
import { ScoreMark } from '../score/score-mark';
import { scoreVerdict } from '../score/verdict';

/**
 * One event of a carousel. The whole card is one link to the event's page. The organiser's listing,
 * Share and "Not interested" each have their own control beside the card, never inside it (L2-300, L2-311).
 */
@Component({
  selector: 'og-carousel-card',
  imports: [NgTemplateOutlet, Destination, Landscape, NotInterestedButton, ScoreMark, ShareLink],
  host: { '[class.hideable]': 'hideable' },
  styleUrl: './carousel-card.scss',
  templateUrl: './carousel-card.html',
})
export class CarouselCard {
  readonly showDates = input(false);
  readonly event = input.required<CarouselEvent>();
  /** Its place in a ranked row such as Top 10 for you this week (L2-416 criterion 4). */
  readonly rank = input<number | null>(null);
  /** The household's date, so an event on another day leads with its weekday. */
  readonly today = input.required<string>();
  protected readonly hideable = !!inject(NOT_INTERESTED, { optional: true });
  /** The event's Share page, when it can be shared. */
  readonly share = input<string | null>(null);
  protected readonly url = computed(() =>
    /^https?:\/\//i.test(this.event().url) ? this.event().url : null,
  );
  protected readonly page = computed(() => {
    const { title, venue, id } = this.event();
    return eventLink(title, venue, id) ?? '';
  });
  /** A picture Oggio hosts, or the event's public photo the team chose (L2-137 criterion 3). */
  protected readonly image = linkedSignal(() => {
    const path = this.event().imagePath;
    return path?.startsWith('/images/') || path?.startsWith('/api/events/') ? path : null;
  });
  private readonly when = computed(() => {
    // Read the wall time as written. The browser's own zone plays no part.
    const [date, time] = this.event().start.split('T');
    const [hour, minute] = time.split(':').map(Number);
    const clock = `${hour % 12 || 12}:${String(minute).padStart(2, '0')} ${hour < 12 ? 'AM' : 'PM'}`;
    const other = date !== this.today().slice(0, 10);
    const day = (weekday: 'short' | 'long') =>
      new Intl.DateTimeFormat('en-CA', {
        weekday,
        timeZone: 'UTC',
        ...(this.showDates()
          ? ({
              month: 'short',
              day: 'numeric',
              ...(date.slice(0, 4) !== this.today().slice(0, 4) ? { year: 'numeric' } : {}),
            } as const)
          : {}),
      }).format(Date.parse(date));
    return {
      line: other ? `${day('short')} ${clock}` : clock,
      name: other ? `${day('long')} ${clock}` : clock,
    };
  });
  private readonly price = computed(() => {
    const price = this.event().price;
    if (this.event().cost) return this.event().cost;
    if (price === null) return 'Check price';
    if (!price) return 'Free';
    return '$' + (Number.isInteger(price) ? price : price.toFixed(2));
  });
  protected readonly free = computed(() => this.event().price === 0);
  protected readonly line = computed(() =>
    [
      this.when().line,
      this.event().minutes === null ? '' : `${this.event().minutes} min`,
      this.free() ? '' : this.price(),
    ]
      .filter(Boolean)
      .join(' · '),
  );
  protected readonly name = computed(() => {
    const { title, venue, minutes, mode, score } = this.event();
    const rated =
      score === null
        ? 'New: not enough to score yet'
        : `Oggio score ${score}, ${scoreVerdict(score).verdict}`;
    const travel = minutes === null ? '' : `${minutes}-minute ${mode}, `;
    const place = this.rank() === null ? '' : `${this.rank()}. `;
    return `${place}${title}, ${this.when().name}, ${travel}${this.price()}, ${venue}, ${rated}`;
  });
}
