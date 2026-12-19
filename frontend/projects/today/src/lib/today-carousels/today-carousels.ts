import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  signal,
  untracked,
} from '@angular/core';
import { OutingsClient, SharingClient, type Day, type Pick } from '@oggio/api';
import {
  Announcement,
  Button,
  ChipRow,
  Destination,
  EmptyState,
  EventCarousel,
  Icon,
  InlineMessage,
  licenceSources,
  ListingSource,
  SAVE_EVENT,
  Skeleton,
  Toast,
} from '@oggio/components';
import { TodayReturn } from '../today-return';
import { fitsVibe, narrow, VIBES, WHENS } from './today-filters';
import { TodaySaves } from './today-saves';

/** Everything else on today: the rows under the picks, loaded after them. */
@Component({
  selector: 'og-today-carousels',
  imports: [
    Announcement,
    Button,
    ChipRow,
    Destination,
    EmptyState,
    EventCarousel,
    Icon,
    InlineMessage,
    ListingSource,
    Skeleton,
    Toast,
  ],
  providers: [TodaySaves, { provide: SAVE_EVENT, useExisting: TodaySaves }],
  styleUrl: './today-carousels.scss',
  templateUrl: './today-carousels.html',
})
export class TodayCarousels {
  readonly day = input.required<Day>();
  protected readonly source = inject(OutingsClient).carousels();
  private readonly sharing = inject(SharingClient);
  protected readonly share = (id: string) => this.sharing.address('event', id);
  private readonly place = inject(TodayReturn);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  /** Set on the way back from a carousel's page: its rows show at once, where they were. */
  private readonly left = this.place.take();
  protected readonly value = computed(() =>
    this.source.hasValue() ? this.source.value() : this.left?.day,
  );
  /** Every row the server sent, before the chips narrow them. */
  protected readonly allRows = computed(() => this.value()?.carousels ?? []);
  protected readonly vibes = VIBES;
  protected readonly whens = WHENS;
  /** Chosen on this page only and never saved (L2-415 criterion 4). */
  protected readonly vibe = signal<string | null>('all');
  protected readonly when = signal<string | null>(null);
  private readonly chosenVibe = computed(() => this.vibe() ?? 'all');
  protected readonly filtered = computed(() => this.chosenVibe() !== 'all' || !!this.when());
  /** The rows the chips keep. A row left with nothing is hidden. */
  protected readonly rows = computed(() =>
    this.filtered()
      ? this.allRows()
          .map((row) => narrow(row, this.chosenVibe(), this.when(), this.day().date))
          .filter((row) => row.count > 0)
      : this.allRows(),
  );
  // Asked only once rows have come, and never for the unfiltered browse mode.
  protected readonly topSource = inject(OutingsClient).top(
    () => !!this.allRows().length && !this.unfiltered(),
  );
  /** Top 10 for you this week: ranks come from the full list, then the vibe narrows it (L2-416). */
  private readonly topEvents = computed(() =>
    this.topSource.hasValue() && !this.unfiltered() ? this.topSource.value().events : [],
  );
  protected readonly ranks = computed(
    () => new Map(this.topEvents().map((event, index) => [event.id, index + 1])),
  );
  protected readonly top = computed(() => {
    const events = this.topEvents().filter((event) => fitsVibe(event.vibes, this.chosenVibe()));
    return events.length
      ? {
          slug: 'top',
          title: 'Top 10 for you this week',
          note: 'Ranked for your household',
          size: 'standard' as const,
          count: events.length,
          events,
        }
      : null;
  });
  protected readonly saves = inject(TodaySaves);
  protected readonly weekAhead = { href: '/ahead', name: 'See all of the week ahead' };
  /** Said once when the chips change what shows (L2-415 criterion 8). */
  protected readonly matches = computed(() => {
    if (!this.filtered()) return '';
    const count = new Set(this.rows().flatMap((row) => row.events.map((event) => event.id))).size;
    return `${count} ${count === 1 ? 'event matches' : 'events match'}`;
  });

  protected clear() {
    this.vibe.set('all');
    this.when.set(null);
  }
  protected readonly unfiltered = computed(
    () => this.value()?.unfiltered ?? this.day().unfilteredCarousels ?? false,
  );
  protected readonly heading = computed(() =>
    this.unfiltered() ? 'Browse events' : 'Everything else on today',
  );
  protected readonly summary = computed(() => {
    const total = this.value()?.total;
    if (!total) return '';
    if (this.unfiltered()) return `${total} ${total === 1 ? 'event' : 'events'}`;
    const { travelLimit, travelMode } = this.day();
    const range = travelLimit ? ` within a ${travelLimit}-minute ${travelMode}` : ' nearby';
    return `${total} more ${total === 1 ? 'event' : 'events'}${range}`;
  });
  /** One line for each source that asks for credit, however many rows use it. */
  protected readonly licences = computed(() =>
    licenceSources(this.allRows().flatMap((row) => row.events)).map(
      (item) => ({ ...item, verifiedToday: false }) as unknown as Pick,
    ),
  );

  protected leave(slug: string) {
    this.place.leave(slug, this.value()!);
  }

  constructor() {
    const injector = inject(Injector);
    void this.sharing.check();
    if (this.left) {
      const { slug, scroll } = this.left;
      afterNextRender(
        async () => {
          // The router scrolls to the top a moment after it arrives. Go back down after that.
          await this.place.settled;
          window.scrollTo({ top: scroll, behavior: 'instant' });
          // Today's heading takes focus as the page renders. The link takes it back after that.
          requestAnimationFrame(() => this.focus(slug));
          // A row that no longer qualifies leaves once the fresh rows arrive.
          const watch = effect(
            () => {
              if (!this.source.hasValue()) return;
              watch.destroy();
              if (!this.allRows().some((row) => row.slug === slug))
                afterNextRender(() => this.focus(slug), { injector });
            },
            { injector },
          );
        },
        { injector },
      );
    }
    let first = true;
    // Fresh picks can change what else qualifies. The rows stay up while it is read again.
    effect(() => {
      this.day();
      if (!first) untracked(() => this.source.reload());
      first = false;
    });
  }

  private focus(slug: string) {
    const link = this.host.querySelector<HTMLElement>(`[data-slug="${CSS.escape(slug)}"] .all`);
    (link ?? this.host.querySelector<HTMLElement>('#browse-title'))?.focus({ preventScroll: true });
  }
}
