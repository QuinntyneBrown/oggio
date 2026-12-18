import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import { BrandMark, Button, Icon, Link, ShareSheet, Skeleton, Toast } from '@oggio/components';

interface Period {
  weekday: number;
  opens: string;
  closes: string;
}

/** One restaurant as `GET /api/restaurants/{slug}` sends it (L2-375). */
interface Page {
  slug: string;
  name: string;
  cuisine: string;
  summary: string;
  description: string;
  address: string;
  area: string;
  priceRange: number | null;
  website: string;
  phone: string;
  bookingLink: string;
  familyDetails: string[];
  dietaryOptions: string[];
  hours: { weekday: number; periods: Period[] }[];
  openNow: boolean;
  /** "until 15:00", "Opens today at 11:30" or "Closed today"; may be empty. */
  note?: string;
  photos: { src: string; alt: string; illustration?: boolean }[];
}

const DAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

/** A restaurant's public page: photos, hours, address, family details and how to book (L2-386). Anyone may open it. */
@Component({
  selector: 'og-restaurant',
  imports: [BrandMark, Button, Icon, Link, ShareSheet, Skeleton, Toast],
  host: { class: 'og-ui' },
  styleUrl: './restaurant.scss',
  template: `
    <header>
      <a class="home" href="/"><og-brand-mark [wordmark]="true" size="lg" label="Oggio" /></a>
      <og-link href="/restaurants" size="sm">All places to eat</og-link>
    </header>
    <main id="restaurant" [attr.aria-busy]="source.isLoading() ? 'true' : null">
      @if (missing()) {
        <section class="note">
          <h1>We can’t find that restaurant</h1>
          <og-link href="/restaurants" variant="primary">See all places to eat</og-link>
        </section>
      } @else if (source.error()) {
        <section class="note" role="alert">
          <h1>Couldn’t load this restaurant</h1>
          <button type="button" (click)="source.reload()">Try again</button>
        </section>
      } @else if (page(); as r) {
        @if (r.photos[0]; as photo) {
          <figure>
            <img [src]="photo.src" [alt]="photo.alt" />
            @if (photo.illustration) {
              <figcaption class="illustration">Illustration</figcaption>
            }
          </figure>
        }
        @if (r.photos.length > 1) {
          <ul class="gallery" aria-label="More photos">
            @for (more of r.photos.slice(1); track more.src) {
              <li>
                <figure>
                  <img [src]="more.src" [alt]="more.alt" loading="lazy" />
                  @if (more.illustration) {
                    <figcaption class="illustration">Illustration</figcaption>
                  }
                </figure>
              </li>
            }
          </ul>
        }
        <h1>{{ r.name }}</h1>
        <p class="meta">
          {{ r.cuisine }}{{ r.priceRange ? ' · ' + '$'.repeat(r.priceRange) : '' }} ·
          {{ r.area }}
        </p>
        <p class="status" [class.open]="r.openNow">
          {{ r.openNow ? 'Open now' + (r.note ? ' · ' + r.note : '') : r.note || 'Closed now' }}
        </p>
        @if (r.description || r.summary) {
          <p>{{ r.description || r.summary }}</p>
        }
        <og-button variant="secondary" size="sm" (activated)="sharing.set(true)">Share</og-button>
        <og-share-sheet
          [(open)]="sharing"
          heading="Share this restaurant"
          [url]="'https://oggio.ca/r/' + r.slug"
          [title]="r.name"
          [line]="r.cuisine + ' · ' + r.area"
          [text]="r.name + ' — ' + r.cuisine + ' in ' + r.area"
          (copied)="copied.set(true)"
        />
        <og-toast [(open)]="copied" tone="success">Link copied</og-toast>
        <div class="columns">
          <section aria-labelledby="hours">
            <h2 id="hours">Opening hours</h2>
            <dl>
              @for (day of r.hours; track day.weekday) {
                <dt>{{ days[day.weekday] }}</dt>
                <dd>{{ times(day.periods) }}</dd>
              }
            </dl>
          </section>
          <section aria-labelledby="where">
            <h2 id="where">Find it</h2>
            <p>{{ r.address }}</p>
            <div class="restaurant-map" role="img" [attr.aria-label]="'Map showing ' + r.address">
              <og-icon name="map-pin" />
            </div>
            <og-link [href]="directions(r)" size="sm">Get directions</og-link>
            @if (r.bookingLink) {
              <og-link [href]="r.bookingLink" variant="primary" size="sm">Book a table</og-link>
            }
            @if (r.website) {
              <og-link [href]="r.website" size="sm">Website</og-link>
            }
            @if (r.phone) {
              <og-link [href]="'tel:' + r.phone" size="sm">Call {{ r.phone }}</og-link>
            }
          </section>
          @if (r.familyDetails.length || r.dietaryOptions.length) {
            <section aria-labelledby="family">
              <h2 id="family">For families</h2>
              <ul>
                @for (item of r.familyDetails; track item) {
                  <li>{{ words(item) }}</li>
                }
                @for (item of r.dietaryOptions; track item) {
                  <li>{{ words(item) }}</li>
                }
              </ul>
            </section>
          }
        </div>
      } @else {
        <p class="waiting" role="status">Loading…</p>
        <div class="placeholders" aria-hidden="true">
          <og-skeleton shape="art" />
          <og-skeleton shape="title" width="60%" />
          <og-skeleton />
          <og-skeleton width="70%" />
        </div>
      }
    </main>
  `,
})
export class RestaurantRoute {
  private readonly slug = toSignal(
    inject(ActivatedRoute).paramMap.pipe(map((params) => params.get('slug') ?? '')),
    { requireSync: true },
  );
  protected readonly days = DAYS;
  protected readonly sharing = signal(false);
  protected readonly copied = signal(false);
  /** The answer is public, so the request carries no cookie. */
  protected readonly source = httpResource<Page>(() => ({
    url: '/api/restaurants/' + encodeURIComponent(this.slug()),
    credentials: 'omit',
  }));
  protected readonly page = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  protected readonly missing = computed(() => {
    const error = this.source.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  constructor() {
    const title = inject(Title);
    effect(() =>
      title.setTitle(
        (this.missing() ? 'This restaurant isn’t available' : (this.page()?.name ?? 'Restaurant')) +
          ' · Oggio',
      ),
    );
    // An old address still opens, and the bar then shows the current one (L2-376).
    const router = inject(Router);
    effect(() => {
      const page = this.page();
      if (page && page.slug !== this.slug())
        void router.navigate(['/r', page.slug], { replaceUrl: true });
    });
  }

  protected times(periods: Period[]) {
    return periods.length ? periods.map((p) => `${p.opens} – ${p.closes}`).join(', ') : 'Closed';
  }

  protected directions(page: Page) {
    return 'https://www.google.com/maps/dir/?api=1&destination=' + encodeURIComponent(page.address);
  }

  /** "kidsMenu" reads as "Kids menu". */
  protected words(item: string) {
    const text = item.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
    return text.charAt(0).toUpperCase() + text.slice(1);
  }
}
