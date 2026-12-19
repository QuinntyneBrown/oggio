import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute } from '@angular/router';
import { map } from 'rxjs';
import { OutingsClient, SharingClient } from '@oggio/api';
import {
  Button,
  CarouselCard,
  CarouselFilm,
  CarouselPlace,
  carouselKey,
  Destination,
  inTurn,
  Icon,
  licenceSources,
  ListingSource,
  PageHeading,
  Skeleton,
} from '@oggio/components';
import type { Pick } from '@oggio/api';

/** Every card of one carousel: its events, and any films and places to eat. */
@Component({
  selector: 'og-today-carousel',
  imports: [
    Button,
    CarouselCard,
    CarouselFilm,
    CarouselPlace,
    Destination,
    Icon,
    ListingSource,
    PageHeading,
    Skeleton,
  ],
  styleUrl: './today-carousel.scss',
  templateUrl: './today-carousel.html',
})
export class TodayCarouselPage {
  private readonly slug = toSignal(
    inject(ActivatedRoute).paramMap.pipe(map((params) => params.get('slug') ?? '')),
    { requireSync: true },
  );
  private readonly sharing = inject(SharingClient);
  protected readonly share = (id: string) => this.sharing.address('event', id);
  protected readonly source = inject(OutingsClient).carousel(this.slug);
  /** A row that has gone is named only by its address. */
  protected readonly when = computed(() =>
    this.slug() === 'this-weekend' ? 'this weekend' : 'today',
  );
  protected readonly gone = computed(() => {
    const error = this.source.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });
  protected readonly row = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  /** Every card, one of each kind in turn (L2-414). */
  protected readonly items = computed(() => {
    const row = this.row();
    return row ? inTurn(row.events, row.films, row.restaurants) : [];
  });
  protected readonly key = carouselKey;
  protected readonly count = computed(() => {
    const row = this.row();
    if (!row) return '';
    // A film or a place to eat is not an event (L2-414 criterion 11).
    if (row.films?.length || row.restaurants?.length) return `${row.count} to browse`;
    const events = row.count === 1 ? 'event' : 'events';
    if (row.unfiltered) return row.count ? `${row.count} ${events}` : 'No events yet.';
    return `${row.count} ${events} ${row.weekend ? 'this weekend' : 'today'}`;
  });
  protected readonly licences = computed(() =>
    licenceSources(this.row()?.events ?? []).map(
      (item) => ({ ...item, verifiedToday: false }) as unknown as Pick,
    ),
  );

  constructor() {
    void this.sharing.check();
    const title = inject(Title);
    // The tab and the history entry carry the carousel's own title.
    effect(() => {
      const row = this.row();
      if (row) title.setTitle(row.title + ' · Oggio');
    });
  }
}
