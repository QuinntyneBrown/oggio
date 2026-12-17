import { Component, input } from '@angular/core';

/** The event's address, and where the page's details came from. */
@Component({
  selector: 'og-event-foot',
  host: { class: 'og-ui' },
  styleUrl: './event-foot.scss',
  templateUrl: './event-foot.html',
})
export class EventFoot {
  readonly slug = input.required<string>();
  /** The organiser's name, or the listing's host. */
  readonly organiser = input('');
  readonly listing = input(false);
}
