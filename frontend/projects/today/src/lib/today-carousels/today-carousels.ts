import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  untracked,
} from '@angular/core';
import { OutingsClient, SharingClient, type Day, type Pick } from '@oggio/api';
import {
  Announcement,
  Button,
  Destination,
  EmptyState,
  EventCarousel,
  Icon,
  InlineMessage,
  licenceSources,
  ListingSource,
  Skeleton,
} from '@oggio/components';
import { TodayReturn } from '../today-return';

/** Everything else on today: the rows under the picks, loaded after them. */
@Component({
  selector: 'og-today-carousels',
  imports: [
    Announcement,
    Button,
    Destination,
    EmptyState,
    EventCarousel,
    Icon,
    InlineMessage,
    ListingSource,
    Skeleton,
  ],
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
  protected readonly rows = computed(() => this.value()?.carousels ?? []);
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
    licenceSources(this.rows().flatMap((row) => row.events)).map(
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
              if (!this.rows().some((row) => row.slug === slug))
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
    (link ?? this.host.querySelector<HTMLElement>('h2'))?.focus({ preventScroll: true });
  }
}
