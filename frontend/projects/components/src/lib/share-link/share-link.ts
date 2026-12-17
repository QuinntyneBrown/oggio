import { Component, input } from '@angular/core';
import { Destination } from '../destination';
import { Icon } from '../icon/icon';
import { Link } from '../link/link';

/** L2-285: opens an event's Share page. Its name is "Share {title}" however little of it shows. */
@Component({
  selector: 'og-share-link',
  imports: [Destination, Icon, Link],
  styleUrl: './share-link.scss',
  template: `
    @if (round()) {
      <a [ogDestination]="href()" [attr.aria-label]="'Share ' + title()"
        ><span><og-icon name="share" /></span
      ></a>
    } @else {
      <og-link variant="secondary" [size]="size()" [href]="href()"
        ><og-icon name="share" />Share<span class="sr-only"> {{ title() }}</span></og-link
      >
    }
  `,
})
export class ShareLink {
  readonly href = input.required<string>();
  readonly title = input.required<string>();
  readonly size = input<'sm' | 'md'>('sm');
  /** Only the icon, to sit over a picture. */
  readonly round = input(false);
}
