import { httpResource } from '@angular/common/http';
import { Component, computed } from '@angular/core';

interface Place {
  slug: string;
  name: string;
  cuisine: string;
  priceRange: number | null;
  openNow: boolean;
}

/**
 * "Eat nearby": a few places to eat after an event's details, when staff have turned restaurants in feeds on (L2-389).
 * It shows nothing while they are off, when there are none, or when they could not be read. A restaurant is never an event.
 */
@Component({
  selector: 'og-eat-nearby',
  host: { class: 'og-ui' },
  styles: `
    :host {
      display: block;
    }
    ul {
      display: grid;
      gap: var(--space-3);
      padding: 0;
      list-style: none;
      grid-template-columns: repeat(auto-fill, minmax(14rem, 1fr));
    }
    a {
      display: flex;
      flex-direction: column;
      min-height: 2.75rem;
      padding: var(--space-3) var(--space-4);
      border: 1px dashed var(--color-border-strong, currentColor);
      border-radius: var(--radius-lg);
      color: inherit;
      text-decoration: none;
    }
    .kind,
    .meta {
      color: var(--color-fg-muted);
    }
    .name {
      font-weight: 700;
    }
  `,
  template: `
    @if (places().length) {
      <section aria-labelledby="eat-nearby">
        <h2 id="eat-nearby">Eat nearby</h2>
        <ul>
          @for (place of places(); track place.slug) {
            <li>
              <a [href]="'/r/' + place.slug">
                <span class="kind"
                  >Place to eat · {{ place.openNow ? 'Open now' : 'Closed now' }}</span
                >
                <span class="name">{{ place.name }}</span>
                <span class="meta"
                  >{{ place.cuisine
                  }}{{ place.priceRange ? ' · ' + '$'.repeat(place.priceRange) : '' }}</span
                >
              </a>
            </li>
          }
        </ul>
      </section>
    }
  `,
})
export class EatNearby {
  private readonly source = httpResource<{ enabled: boolean; restaurants: Place[] }>(() => ({
    url: '/api/restaurants/feed',
    credentials: 'omit',
  }));
  protected readonly places = computed(() =>
    this.source.hasValue() && this.source.value().enabled ? this.source.value().restaurants : [],
  );
}
