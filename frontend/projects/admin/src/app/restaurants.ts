import { Component, computed, effect, inject, resource, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  Button,
  Link,
  PageHeading,
  TagFilter,
  TagList,
  TextField,
  tagsInUse,
  tagsPass,
} from '@oggio/components';
import { editedWhen } from './collection-words';
import { LoadState } from './load-state';
import { RestaurantsApi, type RestaurantRow } from './restaurants-api';
import { noTags, tagParams, tagsAsked } from './tag-address';

const LABEL = { published: 'Published', draft: 'Draft', closed: 'Closed' } as const;

/** Oggio Admin › Restaurants: find a restaurant, change whether families see it, or remove it (L2-387). */
@Component({
  selector: 'og-restaurants',
  imports: [Button, Link, LoadState, PageHeading, RouterLink, TagFilter, TagList, TextField],
  styles: `
    ul {
      display: grid;
      gap: var(--space-3);
      padding: 0;
      list-style: none;
    }
    li {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-3);
      align-items: center;
      justify-content: space-between;
      padding: var(--space-3) var(--space-4);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
    }
    .cover {
      border-radius: var(--radius-md);
      object-fit: cover;
    }
    .muted {
      color: var(--color-fg-muted);
    }
    og-tag-filter {
      display: block;
      max-width: 24rem;
      margin-block: var(--space-4);
    }
    og-tag-list {
      display: block;
      margin-top: var(--space-1);
    }
    .filters {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-2);
      margin-block: var(--space-4);
    }
    .filters button {
      min-height: 2.75rem;
    }
    .feed {
      margin-block: var(--space-4);
    }
    .feed select {
      min-height: 2.75rem;
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-2);
    }
    [role='alertdialog'] {
      padding: var(--space-4);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
      margin-block: var(--space-4);
    }
  `,
  template: `
    <div class="page-heading">
      <div>
        <h1 ogPageHeading>Restaurants</h1>
        <p>
          {{ rows().length }} {{ rows().length === 1 ? 'restaurant' : 'restaurants' }} ·
          {{ rows().length - published() }} not shown to families
        </p>
      </div>
      <og-link href="/restaurants/new" variant="primary">Add restaurant</og-link>
    </div>
    @if (feed.hasValue()) {
      <section class="feed" aria-labelledby="feed-title">
        <h2 id="feed-title">Restaurants in feeds</h2>
        <p class="muted">
          Today and event pages show a few places to eat for the family’s area. Off until you choose
          a number.
        </p>
        <label
          >How many
          <select (change)="setFeed(+$any($event.target).value)">
            @for (n of counts(); track n) {
              <option [value]="n" [selected]="n === feed.value().count">
                {{ n === 0 ? 'Off' : n }}
              </option>
            }
          </select>
        </label>
        <p role="status">{{ feedNotice() }}</p>
      </section>
    }
    <og-load-state
      label="restaurants"
      [loading]="source.isLoading()"
      [error]="source.error()"
      (retry)="source.reload()"
    >
      @if (!rows().length) {
        <h2>No restaurants yet</h2>
        <p>Add the first place to eat, then publish it when it is ready.</p>
      } @else {
        <div class="filters" role="group" aria-label="Show">
          @for (item of filters(); track item.label) {
            <button
              type="button"
              [attr.aria-pressed]="status() === item.status"
              (click)="status.set(item.status)"
            >
              {{ item.label }} <span>{{ item.count }}</span>
            </button>
          }
        </div>
        <div class="filters">
          <label
            >Area
            <select (change)="area.set($any($event.target).value)">
              <option value="" [selected]="!area()">Any area</option>
              @for (item of areas(); track item) {
                <option [value]="item" [selected]="item === area()">{{ item }}</option>
              }
            </select>
          </label>
          <label
            >Cuisine
            <select (change)="cuisine.set($any($event.target).value)">
              <option value="" [selected]="!cuisine()">Any cuisine</option>
              @for (item of cuisines(); track item) {
                <option [value]="item" [selected]="item === cuisine()">{{ item }}</option>
              }
            </select>
          </label>
        </div>
        @if (tagsInUse().length || tags().must.length || tags().not.length) {
          <og-tag-filter [available]="tagsInUse()" [choice]="tags()" (changed)="tags.set($event)" />
        }
        <label class="bare"
          ><input
            type="checkbox"
            [checked]="bare()"
            (change)="bare.set($any($event.target).checked)"
          />
          Missing a photo</label
        >
        <og-text-field
          type="search"
          icon="search"
          label="Find a restaurant"
          placeholder="Find a restaurant"
          autocomplete="off"
          [(value)]="words"
        />
        @if (asking(); as row) {
          <section role="alertdialog" aria-labelledby="remove-title" aria-describedby="remove-text">
            <h2 id="remove-title">Remove {{ row.name }}?</h2>
            <p id="remove-text">
              Families will no longer see it, and its page stops opening. Collections that hold it
              drop it. This can’t be undone.
            </p>
            <og-button variant="danger" (activated)="remove(row)">Remove restaurant</og-button>
            <og-button variant="secondary" (activated)="asking.set(null)">Cancel</og-button>
          </section>
        }
        <p class="muted" role="status">{{ shown().length ? '' : 'No restaurants match.' }}</p>
        @if (!shown().length) {
          <og-button variant="link" (activated)="clear()">Clear filters</og-button>
        }
        <ul>
          @for (row of shown(); track row.id) {
            <li>
              @if (row.cover) {
                <img class="cover" [src]="row.cover" alt="" width="48" height="48" />
              }
              <div>
                <a [routerLink]="['/restaurants', row.id]"
                  ><strong>{{ row.name }}</strong></a
                >
                <div class="muted">
                  {{ row.cuisine }} · {{ row.area
                  }}{{ row.priceRange ? ' · ' + '$'.repeat(row.priceRange) : '' }} ·
                  {{ label[row.status] }}{{ row.photos === 0 ? ' · No photo' : '' }} · Changed
                  {{ changed(row.updatedAt) }}
                </div>
                <og-tag-list [tags]="row.tags ?? []" [marked]="tags().must" />
              </div>
              <div class="actions">
                @if (row.status === 'published') {
                  <og-button variant="secondary" size="sm" (activated)="move(row, 'unpublish')"
                    >Unpublish</og-button
                  >
                  <og-button variant="secondary" size="sm" (activated)="move(row, 'close')"
                    >Mark closed</og-button
                  >
                } @else {
                  <og-button variant="secondary" size="sm" (activated)="move(row, 'publish')"
                    >Publish</og-button
                  >
                }
                <og-button variant="ghost" size="sm" (activated)="asking.set(row)"
                  >Remove…</og-button
                >
              </div>
            </li>
          }
        </ul>
        @if (failed()) {
          <p role="alert">{{ failed() }}</p>
        }
      }
    </og-load-state>
  `,
})
export class Restaurants {
  private readonly api = inject(RestaurantsApi);
  protected readonly label = LABEL;
  protected readonly changed = (at: string) => editedWhen(at);
  protected readonly feed = resource({ loader: () => this.api.feed() });
  protected readonly feedNotice = signal('');
  protected readonly counts = computed(() =>
    Array.from({ length: (this.feed.hasValue() ? this.feed.value().most : 0) + 1 }, (_, n) => n),
  );
  protected readonly source = resource({ loader: () => this.api.list() });
  protected readonly rows = computed(() =>
    this.source.hasValue() ? this.source.value().restaurants : [],
  );
  protected readonly published = computed(
    () => this.rows().filter((row) => row.status === 'published').length,
  );
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly asked = this.route.snapshot.queryParamMap;
  /** The choices live in the address, so a reload or a shared link shows the same list (L2-387). */
  protected readonly status = signal<RestaurantRow['status'] | null>(
    (['published', 'draft', 'closed'] as const).find((x) => x === this.asked.get('status')) ?? null,
  );
  protected readonly area = signal(this.asked.get('area') ?? '');
  protected readonly cuisine = signal(this.asked.get('cuisine') ?? '');
  protected readonly words = signal(this.asked.get('q') ?? '');
  protected readonly bare = signal(this.asked.get('photo') === 'missing');
  protected readonly tags = signal(tagsAsked(this.asked));
  protected readonly tagsInUse = computed(() =>
    tagsInUse(this.rows().map((row) => row.tags ?? [])),
  );
  protected clear() {
    this.status.set(null);
    this.area.set('');
    this.cuisine.set('');
    this.bare.set(false);
    this.words.set('');
    this.tags.set(noTags);
  }
  protected readonly areas = computed(() =>
    [
      ...new Set(
        this.rows()
          .map((row) => row.area)
          .filter(Boolean),
      ),
    ].sort(),
  );
  protected readonly cuisines = computed(() =>
    [
      ...new Set(
        this.rows()
          .map((row) => row.cuisine)
          .filter(Boolean),
      ),
    ].sort(),
  );
  protected readonly asking = signal<RestaurantRow | null>(null);
  protected readonly failed = signal('');
  protected readonly filters = computed(() =>
    (
      [
        ['All', null],
        ['Published', 'published'],
        ['Drafts', 'draft'],
        ['Closed', 'closed'],
      ] as const
    ).map(([label, status]) => ({
      label,
      status,
      count: this.rows().filter((row) => !status || row.status === status).length,
    })),
  );
  protected readonly shown = computed(() => {
    const words = this.words().trim().toLowerCase();
    return this.rows().filter(
      (row) =>
        (!this.status() || row.status === this.status()) &&
        (!this.area() || row.area === this.area()) &&
        (!this.cuisine() || row.cuisine === this.cuisine()) &&
        (!this.bare() || row.photos === 0) &&
        tagsPass(row.tags ?? [], this.tags()) &&
        row.name.toLowerCase().includes(words),
    );
  });

  constructor() {
    effect(() => {
      const queryParams = {
        status: this.status() ?? null,
        area: this.area() || null,
        cuisine: this.cuisine() || null,
        photo: this.bare() ? 'missing' : null,
        q: this.words().trim() || null,
        ...tagParams(this.tags()),
      };
      void this.router.navigate([], { relativeTo: this.route, queryParams, replaceUrl: true });
    });
  }

  protected async setFeed(count: number) {
    this.feedNotice.set('');
    try {
      await this.api.setFeed(count);
      this.feedNotice.set(
        count ? `Feeds show up to ${count} restaurants.` : 'Restaurants are off in feeds.',
      );
    } catch {
      this.feedNotice.set('Couldn’t save. Nothing was changed. Try again.');
      this.feed.reload();
    }
  }

  protected async move(row: RestaurantRow, action: 'publish' | 'unpublish' | 'close') {
    this.failed.set('');
    try {
      await this.api[action](row.id);
      this.source.reload();
    } catch {
      this.failed.set(`Couldn’t change ${row.name}. Nothing was saved. Try again.`);
    }
  }

  protected async remove(row: RestaurantRow) {
    this.failed.set('');
    this.asking.set(null);
    try {
      await this.api.remove(row.id);
      this.source.reload();
    } catch {
      this.failed.set(`Couldn’t remove ${row.name}. Nothing was changed. Try again.`);
    }
  }
}
