import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, linkedSignal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import {
  collectionAddress,
  CollectionClient,
  collectionContent,
  FAMILY,
  type CollectionView,
} from '@oggio/api';
import { CollectionPage, eventCount, ShareSheet, Toast, type SignupState } from '@oggio/components';

interface Place {
  slug: string;
  name: string;
  cuisine: string;
  priceRange: number | null;
  openNow: boolean;
}

/** A collection's public page (L2-332 to L2-334). Anyone may open it. */
@Component({
  selector: 'og-collection',
  imports: [CollectionPage, ShareSheet, Toast],
  styles: `
    .eat ul {
      display: grid;
      gap: var(--space-3);
      padding: 0;
      list-style: none;
      grid-template-columns: repeat(auto-fill, minmax(14rem, 1fr));
    }
    .eat a {
      display: flex;
      flex-direction: column;
      min-height: 2.75rem;
      padding: var(--space-3) var(--space-4);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
      color: inherit;
      text-decoration: none;
    }
    .eat .name {
      font-weight: 700;
    }
    .eat .meta {
      color: var(--color-fg-muted);
    }
  `,
  template: `
    <og-collection-page
      [content]="content()"
      [state]="missing() ? 'missing' : source.error() ? 'failed' : 'loading'"
      [member]="member()"
      [signup]="signup()"
      (share)="sharing.set(true)"
      (signUp)="signUp($event)"
      (retry)="source.reload()"
    >
      @if (places().length) {
        <section restaurants aria-labelledby="eat" class="eat">
          <h2 id="eat">Places to eat</h2>
          <ul>
            @for (place of places(); track place.slug) {
              <li>
                <a [href]="'/r/' + place.slug">
                  <span class="name">{{ place.name }}</span>
                  <span class="meta"
                    >{{ place.openNow ? 'Open now' : 'Closed now' }} · {{ place.cuisine
                    }}{{ place.priceRange ? ' · ' + '$'.repeat(place.priceRange) : '' }}</span
                  >
                </a>
              </li>
            }
          </ul>
        </section>
      }
    </og-collection-page>
    @if (view(); as page) {
      <og-share-sheet
        [(open)]="sharing"
        heading="Share this collection"
        [url]="address()"
        [title]="page.name"
        [line]="page.tagline + ' · ' + count()"
        [text]="page.name + ' — ' + page.tagline"
        [photo]="sharing() ? page.share.photo : null"
        (copied)="copied.set(true)"
      />
    }
    <og-toast [(open)]="copied" tone="success">Link copied</og-toast>
  `,
})
export class CollectionRoute {
  private readonly route = inject(ActivatedRoute);
  private readonly slug = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('slug') ?? '')),
    { requireSync: true },
  );
  /** The answer is public, so the request carries no cookie (L2-332 criterion 10). */
  protected readonly source = httpResource<CollectionView>(() => ({
    url: '/api/collections/' + encodeURIComponent(this.slug()),
    credentials: 'omit',
  }));
  protected readonly view = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  /** The published places to eat the team added, after the events (L2-383). Their absence or failure shows nothing. */
  protected readonly restaurants = httpResource<{ restaurants: Place[] }>(() =>
    this.view()
      ? {
          url: '/api/collections/' + encodeURIComponent(this.view()!.slug) + '/restaurants',
          credentials: 'omit',
        }
      : undefined,
  );
  protected readonly places = computed(() =>
    this.restaurants.hasValue() ? this.restaurants.value().restaurants : [],
  );
  protected readonly missing = computed(() => {
    const error = this.source.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });
  private readonly family = inject(FAMILY);
  protected readonly member = computed(() => this.family.state()?.next === null);
  protected readonly sharing = signal(false);
  protected readonly copied = signal(false);
  protected readonly address = computed(() => collectionAddress(this.view()?.slug ?? ''));
  protected readonly count = computed(() => eventCount(this.view()?.count ?? 0));
  protected readonly content = computed(() => {
    const view = this.view();
    return view && collectionContent(view);
  });

  private readonly client = inject(CollectionClient);
  /** Another collection starts afresh. */
  protected readonly signup = linkedSignal<string | undefined, SignupState>({
    source: () => this.view()?.slug,
    computation: () => 'form',
  });

  protected async signUp(email: string) {
    const slug = this.view()!.slug;
    this.signup.set('sending');
    const answer = await this.client.signUp(slug, email);
    if (this.view()?.slug === slug) this.signup.set(answer);
  }

  constructor() {
    const title = inject(Title);
    effect(() => {
      const name = this.missing()
        ? 'This collection isn’t available'
        : (this.view()?.name ?? 'Collection');
      title.setTitle(name + ' · Oggio');
    });
    // An old address still opens. The bar then shows the current one (L2-333 criterion 3).
    const router = inject(Router);
    effect(() => {
      const view = this.view();
      if (view && view.slug !== this.slug())
        void router.navigate(['/c', view.slug], {
          replaceUrl: true,
          queryParamsHandling: 'preserve',
        });
    });
  }
}
