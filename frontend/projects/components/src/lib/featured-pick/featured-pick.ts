import { Component, input, linkedSignal } from '@angular/core';
import type { CollectionEvent } from '../collection-page/collection';
import { Icon } from '../icon/icon';
import { Landscape } from '../landscape/landscape';
import { Link } from '../link/link';
import { uniqueId } from '../unique-id';

/** One event the team chose for a collection, and why (L2-332 criterion 6). */
@Component({
  selector: 'og-featured-pick',
  imports: [Icon, Landscape, Link],
  host: { class: 'og-ui' },
  styleUrl: './featured-pick.scss',
  template: `
    @let item = event();
    <section [attr.aria-labelledby]="id">
      <div class="art" aria-hidden="true">
        @if (image(); as path) {
          <img [src]="path" alt="" loading="lazy" decoding="async" (error)="image.set(null)" />
        } @else {
          <og-landscape />
        }
      </div>
      <div class="words">
        <p class="eyebrow">Our pick</p>
        <h2 [id]="id">{{ item.title }}</h2>
        <p class="why">{{ why() }}</p>
        <ul>
          <li><og-icon name="clock" />{{ item.when }}</li>
          <li><og-icon name="map-pin" />{{ item.venue }}</li>
        </ul>
        <og-link class="see" variant="primary" [href]="item.href"
          >See the event<span class="sr-only">: {{ item.title }}</span></og-link
        >
      </div>
    </section>
  `,
})
export class FeaturedPick {
  readonly event = input.required<CollectionEvent>();
  readonly why = input.required<string>();
  protected readonly id = uniqueId();
  protected readonly image = linkedSignal(() => this.event().photo ?? null);
}
