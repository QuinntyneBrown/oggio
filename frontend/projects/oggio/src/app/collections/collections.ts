import { httpResource } from '@angular/common/http';
import { Component, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BrandMark, Link } from '@oggio/components';

/** One collection as `GET /api/collections` lists it (L2-384). */
interface Tile {
  slug: string;
  name: string;
  tagline: string;
  hero: {
    images: { src: string; width: number }[];
    alt: string;
    focus: 'top' | 'middle' | 'bottom';
  };
  events: number;
  restaurants: number;
  /** How many follow its email updates; 0 when the page says nothing. */
  following?: number;
  updatedOn: string;
}

/** The Collections page: every published collection, newest first, the newest as the lead (L2-384). Anyone may open it. */
@Component({
  selector: 'og-collections',
  imports: [BrandMark, Link, RouterLink],
  host: { class: 'og-ui' },
  styleUrl: './collections.scss',
  template: `
    <header>
      <a class="home" href="/"><og-brand-mark [wordmark]="true" size="lg" label="Oggio" /></a>
      <nav aria-label="Site">
        <og-link href="/restaurants" size="sm">Places to eat</og-link>
        <og-link href="/" variant="primary" size="sm">Get your picks</og-link>
      </nav>
    </header>
    <main id="collections" [attr.aria-busy]="source.isLoading() ? 'true' : null">
      <h1>Collections</h1>
      <p class="lede">
        Themed sets of things to do and places to eat, kept up to date by the Oggio team. Follow one
        and we’ll email you when there’s something new.
      </p>
      @if (source.error()) {
        <section class="note" role="alert">
          <h2>Couldn’t load collections.</h2>
          <button type="button" (click)="source.reload()">Try again</button>
        </section>
      } @else if (source.isLoading()) {
        <p class="note" role="status">Loading collections…</p>
      } @else if (tiles().length === 0) {
        <section class="note">
          <h2>No collections yet</h2>
          <p>New ones are added all the time. In the meantime, browse public events.</p>
          <og-link href="/explore">Find events</og-link>
        </section>
      } @else {
        <ul>
          @for (tile of tiles(); track tile.slug; let first = $first) {
            <li [class.lead]="first">
              <a [routerLink]="['/c', tile.slug]">
                @if (tile.hero.images[0]; as image) {
                  <img
                    [src]="image.src"
                    [alt]="first ? tile.hero.alt : ''"
                    [style.object-position]="'50% ' + position(tile.hero.focus)"
                  />
                }
                <span class="words">
                  <span class="name">{{ tile.name }}</span>
                  <span class="tagline">{{ tile.tagline }}</span>
                  <span class="counts">{{ counts(tile) }}</span>
                </span>
              </a>
            </li>
          }
        </ul>
      }
    </main>
  `,
})
export class Collections {
  /** The answer is public, so the request carries no cookie. */
  protected readonly source = httpResource<{ collections: Tile[] }>(() => ({
    url: '/api/collections',
    credentials: 'omit',
  }));
  protected readonly tiles = computed(() =>
    this.source.hasValue() ? this.source.value().collections : [],
  );

  protected position(focus: Tile['hero']['focus']) {
    return focus === 'top' ? '0%' : focus === 'bottom' ? '100%' : '50%';
  }

  protected counts(tile: Tile) {
    const events = `${tile.events} ${tile.events === 1 ? 'event' : 'events'}`;
    const eat = tile.restaurants
      ? `${events} · ${tile.restaurants} ${tile.restaurants === 1 ? 'place' : 'places'} to eat`
      : events;
    return tile.following ? `${eat} · ${tile.following} following` : eat;
  }
}
