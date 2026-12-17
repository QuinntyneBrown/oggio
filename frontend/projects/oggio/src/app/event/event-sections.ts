import { Component, input } from '@angular/core';
import { Destination, Icon, Link, type IconName } from '@oggio/components';

/** One way of getting to an event, with the note staff wrote for it. */
export interface EventWay {
  key: string;
  label: string;
  icon: IconName;
  text: string;
  /** The household's own travel time, when this is how it travels. */
  minutes: string;
}

/** The optional detail of an event, each part under its own heading. A part with nothing is left out (L2-294). */
@Component({
  selector: 'og-event-sections',
  host: { class: 'og-ui' },
  imports: [Destination, Icon, Link],
  styleUrl: './event-sections.scss',
  templateUrl: './event-sections.html',
})
export class EventSections {
  readonly about = input<readonly string[]>([]);
  readonly good = input<readonly string[]>([]);
  readonly ways = input<readonly EventWay[]>([]);
  readonly dates = input<readonly { href: string; label: string }[]>([]);
  /** The map with the venue as its destination. */
  readonly maps = input('');
}
