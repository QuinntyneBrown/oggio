import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import {
  collectionAddress,
  eventDay,
  eventDayLong,
  eventDayShort,
  eventPrice,
  eventTime,
  FAMILY,
  type CollectionCard,
  type CollectionView,
} from '@oggio/api';
import {
  CollectionPage,
  eventCount,
  ShareSheet,
  Toast,
  type CollectionContent,
  type CollectionEvent,
  type CollectionSection,
} from '@oggio/components';

/** "All ages", "Ages 6+" or "Ages 4–10". */
function ages(range: CollectionCard['ages']) {
  if (!range || (range.min <= 0 && range.max >= 99)) return 'All ages';
  return `Ages ${range.min}${range.max >= 99 ? '+' : '–' + range.max}`;
}

function card(event: CollectionCard): CollectionEvent {
  const time = eventTime(event.start);
  const facts = [event.venue, eventPrice(event.price, false), ages(event.ages)];
  return {
    id: event.id,
    href: '/e/' + event.slug,
    title: event.title,
    when: `${eventDayShort(event.start)} · ${time}`,
    venue: event.venue,
    where: facts.join(' · '),
    name: [event.title, eventDayLong(event.start), time, ...facts].join(', '),
    photo: event.photo?.src,
    listing: /^https?:\/\//i.test(event.url ?? '') ? event.url : undefined,
  };
}

/** A kind this version does not know is left out, so the page can gain sections before every tab reloads. */
function section(item: CollectionView['sections'][number]): CollectionSection[] {
  switch (item.kind) {
    case 'carousel':
      return [{ ...item, events: item.events.map(card) }];
    case 'featured':
      return [{ ...item, event: card(item.event) }];
    case 'text':
      return [item];
    default:
      return [];
  }
}

/** A collection's public page (L2-332 to L2-334). Anyone may open it. */
@Component({
  selector: 'og-collection',
  imports: [CollectionPage, ShareSheet, Toast],
  template: `
    <og-collection-page
      [content]="content()"
      [state]="missing() ? 'missing' : source.error() ? 'failed' : 'loading'"
      [member]="member()"
      (share)="sharing.set(true)"
      (retry)="source.reload()"
    />
    @if (view(); as page) {
      <og-share-sheet
        [(open)]="sharing"
        heading="Share this collection"
        [url]="address()"
        [title]="page.name"
        [line]="page.tagline + ' · ' + count()"
        [text]="page.name + ' — ' + page.tagline"
        [photo]="page.share.photo"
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
  protected readonly content = computed<CollectionContent | undefined>(() => {
    const view = this.view();
    if (!view) return undefined;
    const { images, alt, focus } = view.hero;
    return {
      name: view.name,
      tagline: view.tagline,
      intro: view.intro,
      count: view.count,
      address: this.address().replace('https://', ''),
      updated: eventDay(view.updatedOn).split(' ').slice(1).join(' '),
      hero: {
        src: images.at(-1)?.src ?? '',
        srcset: images.map(({ src, width }) => `${src} ${width}w`).join(', '),
        alt,
        focus,
      },
      sections: view.sections.flatMap(section),
    };
  });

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
