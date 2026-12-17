import { Component, computed, input, linkedSignal } from '@angular/core';
import { Destination } from '../destination';
import { Landscape } from '../landscape/landscape';
import { NotInterestedButton } from '../not-interested/not-interested';

/** An event like the one on the page, in the words its card shows. */
export interface SimilarEventCard {
  id: string;
  href: string;
  title: string;
  /** Why it is here: "Also at Rockcliffe Park branch". */
  reason: string;
  /** "Sun 14 Jun · Ottawa". */
  when: string;
  /** "Free · ages 2–6". */
  cost: string;
  photo?: string;
}

/** One event of "You may also like". The whole card is one link. "Not interested" sits beside it (L2-320, L2-322). */
@Component({
  selector: 'og-similar-card',
  imports: [Destination, Landscape, NotInterestedButton],
  styleUrl: './similar-card.scss',
  templateUrl: './similar-card.html',
})
export class SimilarCard {
  readonly event = input.required<SimilarEventCard>();
  /** Whether a household can hide it. */
  readonly hideable = input(false);
  protected readonly image = linkedSignal(() => this.event().photo ?? null);
  protected readonly name = computed(() => {
    const { title, reason, when, cost } = this.event();
    return [title, reason, when, cost].join(', ').replaceAll(' · ', ', ');
  });
}
