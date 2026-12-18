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
 * "Eat nearby" at the end of Today: a few places to eat when staff have turned restaurants in feeds on (L2-389).
 * It shows nothing while they are off, when there are none, or when they could not be read. A restaurant is never a pick.
 */
@Component({
  selector: 'og-today-eat',
  styles: `
    :host {
      display: contents;
    }
    section {
      margin-top: var(--space-6);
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
    .all {
      display: inline-flex;
      align-items: center;
      min-height: 2.75rem;
    }
    .name {
      font-weight: 700;
    }
  `,
  template: `
    @if (places().length) {
      <section aria-labelledby="today-eat">
        <h2 id="today-eat">Places to eat</h2>
        <ul>
          @for (place of places(); track place.slug) {
            <li>
              <a [href]="'/r/' + place.slug">
                <span class="kind">{{ place.openNow ? 'Open now' : 'Closed now' }}</span>
                <span class="name">{{ place.name }}</span>
                <span class="meta"
                  >{{ place.cuisine
                  }}{{ place.priceRange ? ' · ' + '$'.repeat(place.priceRange) : '' }}</span
                >
              </a>
            </li>
          }
        </ul>
        <a class="all" href="/restaurants">See all places to eat</a>
      </section>
    }
  `,
})
export class TodayEat {
  private readonly source = httpResource<{ enabled: boolean; restaurants: Place[] }>(() => ({
    url: '/api/restaurants/feed',
    credentials: 'omit',
  }));
  protected readonly places = computed(() =>
    this.source.hasValue() && this.source.value().enabled ? this.source.value().restaurants : [],
  );
}
