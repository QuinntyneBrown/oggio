import { Component, computed, inject, model, resource, signal } from '@angular/core';
import { Button } from '@oggio/components';
import type { CollectionRestaurant } from './collections-api';
import { RestaurantsApi } from './restaurants-api';

const most = 50;
const SAYS = {
  published: '',
  draft: 'Draft: families can’t see it yet',
  closed: 'Closed: families can’t see it',
  removed: 'Removed: take it out',
} as const;

/** The Places to eat tab: the restaurants of a collection, in the team's order, after its events (L2-383). */
@Component({
  selector: 'og-collection-restaurants-tab',
  imports: [Button],
  styles: `
    ul {
      display: grid;
      gap: var(--space-2);
      padding: 0;
      list-style: none;
    }
    li {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-2);
      align-items: center;
      justify-content: space-between;
      padding: var(--space-3);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
    }
    .muted {
      color: var(--color-fg-muted);
    }
    .add {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-2);
      align-items: end;
    }
    select {
      min-height: 2.75rem;
    }
  `,
  template: `
    <section aria-labelledby="eat-title">
      <h2 id="eat-title">Places to eat</h2>
      <p class="muted">
        Shown after the events, in this order. A restaurant that families can’t see is left out of
        the page until it is published.
      </p>
      <p role="status">{{ restaurants().length }} of {{ most }}</p>
      @if (restaurants().length) {
        <ul>
          @for (item of restaurants(); track item.id; let at = $index) {
            <li>
              <div>
                <strong>{{ item.name }}</strong>
                <div class="muted">
                  {{ item.cuisine }}{{ says[item.status] ? ' · ' + says[item.status] : '' }}
                </div>
              </div>
              <div>
                <og-button
                  variant="ghost"
                  size="sm"
                  [disabled]="at === 0"
                  (activated)="move(at, -1)"
                  >Move {{ item.name }} up</og-button
                >
                <og-button
                  variant="ghost"
                  size="sm"
                  [disabled]="at === restaurants().length - 1"
                  (activated)="move(at, 1)"
                  >Move {{ item.name }} down</og-button
                >
                <og-button variant="ghost" size="sm" (activated)="take(at)"
                  >Remove {{ item.name }}</og-button
                >
              </div>
            </li>
          }
        </ul>
      } @else {
        <p>No restaurants yet. A collection can hold only events, only restaurants or both.</p>
      }
      <div class="add">
        <label
          >Add a restaurant
          <select #pick [disabled]="!choices().length || restaurants().length >= most">
            <option value="">{{ choices().length ? 'Choose' : 'None left to add' }}</option>
            @for (item of choices(); track item.id) {
              <option [value]="item.id">{{ item.name }}</option>
            }
          </select>
        </label>
        <og-button variant="secondary" (activated)="put(pick.value); pick.value = ''"
          >Add restaurant</og-button
        >
      </div>
      @if (list.error()) {
        <p role="alert">Couldn’t load restaurants. Reload to try again.</p>
      }
    </section>
  `,
})
export class CollectionRestaurantsTab {
  protected readonly most = most;
  protected readonly says = SAYS;
  readonly restaurants = model.required<readonly CollectionRestaurant[]>();
  private readonly api = inject(RestaurantsApi);
  protected readonly list = resource({ loader: () => this.api.list() });
  protected readonly typed = signal('');
  protected readonly choices = computed(() => {
    const held = new Set(this.restaurants().map((item) => item.id));
    return (this.list.hasValue() ? this.list.value().restaurants : []).filter(
      (item) => !held.has(item.id),
    );
  });

  protected put(id: string) {
    const found = this.choices().find((item) => item.id === id);
    if (!found || this.restaurants().length >= most) return;
    this.restaurants.set([
      ...this.restaurants(),
      {
        id: found.id,
        slug: found.slug,
        name: found.name,
        cuisine: found.cuisine,
        status: found.status,
      },
    ]);
  }

  protected take(at: number) {
    this.restaurants.set(this.restaurants().filter((_, n) => n !== at));
  }

  protected move(at: number, by: number) {
    const next = [...this.restaurants()];
    [next[at], next[at + by]] = [next[at + by], next[at]];
    this.restaurants.set(next);
  }
}
