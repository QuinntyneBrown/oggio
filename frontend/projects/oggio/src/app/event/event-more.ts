import { Component, input } from '@angular/core';
import { Destination, NotInterestedButton } from '@oggio/components';

/** Up to three events like this one nearby, then where the page's details came from. */
@Component({
  selector: 'og-event-more',
  host: { class: 'og-ui' },
  imports: [Destination, NotInterestedButton],
  styleUrl: './event-more.scss',
  templateUrl: './event-more.html',
})
export class EventMore {
  readonly related = input<
    readonly {
      href: string;
      photo?: string;
      when: string;
      title: string;
      price: string;
      eventId?: string;
    }[]
  >([]);
  readonly slug = input.required<string>();
  /** The organiser's name, or the listing's host. */
  readonly organiser = input('');
  readonly listing = input(false);
}
