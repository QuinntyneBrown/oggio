import { httpResource } from '@angular/common/http';
import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import { BrandMark, Link, Skeleton } from '@oggio/components';

/** One restaurant as `GET /api/restaurants` lists it (L2-375). */
interface Card {
  slug: string;
  name: string;
  cuisine: string;
  summary: string;
  area: string;
  priceRange: number | null;
  openNow: boolean;
  /** "until 15:00", "Opens today at 11:30" or "Closed today"; may be empty. */
  note?: string;
  cover?: { src: string; alt: string; illustration?: boolean };
}

/** The Restaurants page: published places to eat, A to Z, narrowed by filters kept in the address (L2-385). */
@Component({
  selector: 'og-restaurants',
  imports: [BrandMark, Link, Skeleton],
  host: { class: 'og-ui' },
  styleUrl: './restaurants.scss',
  template: `
    <header>
      <a class="home" href="/"><og-brand-mark [wordmark]="true" size="lg" label="Oggio" /></a>
      <nav aria-label="Site">
        <og-link href="/collections" size="sm">Collections</og-link>
        <og-link href="/" variant="primary" size="sm">Get your picks</og-link>
      </nav>
    </header>
    <main id="restaurants" [attr.aria-busy]="source.isLoading() ? 'true' : null">
      <h1>Places to eat</h1>
      <form class="filters" role="search" aria-label="Filters" (submit)="$event.preventDefault()">
        <label
          >Area
          <input
            type="text"
            name="area"
            [value]="filters().area"
            (change)="set('area', $any($event.target).value)"
          />
        </label>
        <label
          >Cuisine
          <input
            type="text"
            name="cuisine"
            [value]="filters().cuisine"
            (change)="set('cuisine', $any($event.target).value)"
          />
        </label>
        <label
          >Price
          <select name="price" (change)="set('price', $any($event.target).value)">
            <option value="" [selected]="!filters().price">Any price</option>
            @for (p of [1, 2, 3]; track p) {
              <option [value]="p" [selected]="filters().price === '' + p">
                {{ dollars(p) }}
              </option>
            }
          </select>
        </label>
        <label class="check">
          <input
            type="checkbox"
            name="openNow"
            [checked]="filters().openNow"
            (change)="set('openNow', $any($event.target).checked ? 'true' : '')"
          />
          Open now
        </label>
        <fieldset class="family">
          <legend>For families</legend>
          @for (item of familyChoices; track item[0]) {
            <label class="check">
              <input
                type="checkbox"
                [name]="item[0]"
                [checked]="filters().family.includes(item[0])"
                (change)="toggle(item[0], $any($event.target).checked)"
              />
              {{ item[1] }}
            </label>
          }
        </fieldset>
      </form>
      @if (source.error()) {
        <section class="note" role="alert">
          <h2>Couldn’t load places to eat</h2>
          <button type="button" (click)="source.reload()">Try again</button>
        </section>
      } @else if (source.isLoading()) {
        <p class="waiting" role="status">Loading places to eat…</p>
        <div class="placeholders" aria-hidden="true">
          @for (n of [1, 2, 3, 4, 5, 6]; track n) {
            <og-skeleton shape="card" />
          }
        </div>
      } @else if (cards().length === 0) {
        <section class="note">
          @if (filtered()) {
            <h2>Nothing matches all of those</h2>
            <button type="button" (click)="clear()">Clear filters</button>
          } @else {
            <h2>No places to eat yet</h2>
            <p>Check back soon, or browse public events.</p>
            <og-link href="/explore">Find events</og-link>
          }
        </section>
      } @else {
        <p class="count" role="status">
          {{ cards().length }} {{ cards().length === 1 ? 'place matches' : 'places match' }}
        </p>
        <ul>
          @for (card of cards(); track card.slug) {
            <li>
              <a [href]="'/r/' + card.slug">
                @if (card.cover; as cover) {
                  <span class="cover">
                    <img [src]="cover.src" [alt]="cover.alt" loading="lazy" />
                    @if (cover.illustration) {
                      <span class="illustration">Illustration</span>
                    }
                  </span>
                }
                <span class="words">
                  <span class="status" [class.open]="card.openNow">{{
                    card.openNow
                      ? 'Open now' + (card.note ? ' · ' + card.note : '')
                      : card.note || 'Closed now'
                  }}</span>
                  <span class="name">{{ card.name }}</span>
                  <span class="meta"
                    >{{ card.cuisine
                    }}{{ card.priceRange ? ' · ' + dollars(card.priceRange) : '' }} ·
                    {{ card.area }}</span
                  >
                </span>
              </a>
            </li>
          }
        </ul>
      }
    </main>
  `,
})
export class Restaurants {
  private readonly router = inject(Router);
  private readonly query = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(map((params) => params)),
    { requireSync: true },
  );
  protected readonly filters = computed(() => ({
    area: this.query().get('area') ?? '',
    cuisine: this.query().get('cuisine') ?? '',
    price: this.query().get('price') ?? '',
    openNow: this.query().get('openNow') === 'true',
    family: (this.query().get('family') ?? '').split(',').filter(Boolean),
  }));
  protected readonly familyChoices = [
    ['kidsMenu', 'Kids’ menu'],
    ['highChairs', 'High chairs'],
    ['patio', 'Patio'],
    ['playArea', 'Play area'],
  ] as const;
  protected readonly filtered = computed(() => {
    const f = this.filters();
    return !!(f.area || f.cuisine || f.price || f.openNow || f.family.length);
  });
  /** The answer is public, so the request carries no cookie. */
  protected readonly source = httpResource<{ restaurants: Card[] }>(() => {
    const f = this.filters();
    const params = new URLSearchParams();
    if (f.area) params.set('area', f.area);
    if (f.cuisine) params.set('cuisine', f.cuisine);
    if (f.price) params.set('price', f.price);
    if (f.openNow) params.set('openNow', 'true');
    if (f.family.length) params.set('family', f.family.join(','));
    return { url: '/api/restaurants?' + params, credentials: 'omit' };
  });
  protected readonly cards = computed(() =>
    this.source.hasValue() ? this.source.value().restaurants : [],
  );

  protected dollars(price: number) {
    return '$'.repeat(price);
  }

  protected set(name: string, value: string) {
    void this.router.navigate([], {
      queryParams: { [name]: value || null },
      queryParamsHandling: 'merge',
    });
  }

  protected toggle(item: string, on: boolean) {
    const chosen = this.filters().family.filter((x) => x !== item);
    this.set('family', (on ? [...chosen, item] : chosen).join(','));
  }

  protected clear() {
    void this.router.navigate([], { queryParams: {} });
  }
}
