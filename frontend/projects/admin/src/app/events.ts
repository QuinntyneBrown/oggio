import {
  afterNextRender,
  ChangeDetectorRef,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { formatDate, Location } from '@angular/common';
import { tagParams, tagsAsked } from './tag-address';
import { EventSearch } from './event-search';
import { EventSearchTools } from './event-search-tools';
import { ActivatedRoute, NavigationStart, Router, RouterLink, Scroll } from '@angular/router';
import { EventsReturn } from './events-return';
import {
  Announcement,
  Button,
  Icon,
  Link,
  Menu,
  PageHeading,
  ScoreBadge,
  TagList,
  Tabs,
  TextField,
} from '@oggio/components';
import { EventList, eventsFound } from './catalogue';
import { LoadState } from './load-state';
import { Feedback } from './feedback';
import { Publish } from './publish';
import { HideSimilar } from './hide-similar';
import { ItemTags } from './item-tags';
import { TagsApi } from './tags-api';
import { SwipeView } from './swipe/swipe-view';
import { InlineImage } from './swipe/inline-image';
import { InlineImages, type InlineSource } from './swipe/inline-images';
import type { SwipeItem } from './swipe/swipe-item';
import { VirtualRows } from './virtual-rows';
import { imagePrompt, type eventRow } from './models';

type Row = ReturnType<typeof eventRow>;

@Component({
  selector: 'og-events',
  imports: [
    Announcement,
    Button,
    Icon,
    Link,
    LoadState,
    Menu,
    PageHeading,
    ScoreBadge,
    Tabs,
    TagList,
    TextField,
    Feedback,
    EventSearchTools,
    Publish,
    HideSimilar,
    ItemTags,
    RouterLink,
    InlineImage,
    SwipeView,
  ],
  // Each event's unsaved picture lives with the page, in both views (L2-410).
  providers: [InlineImages],
  templateUrl: './events.html',
  styleUrl: './events.scss',
})
export class Events {
  private readonly router = inject(Router);
  private readonly feedback = viewChild.required(Feedback);
  private readonly params = inject(ActivatedRoute).snapshot.queryParamMap;
  private readonly returns = inject(EventsReturn);
  /** The place this list was left at, while it is being restored (L2-402). */
  private restoring = this.returns.find(inject(Location).path());
  protected readonly run = this.params.get('run');
  protected readonly source = this.params.get('source');
  protected readonly list = new EventList(
    this.run ? { run: this.run, ...(this.source ? { source: this.source } : {}) } : {},
  );
  protected readonly pending = signal<Row | null>(null);
  /** The list, or one event at a time as a card (L2-407). */
  protected readonly view = signal<'list' | 'swipe'>(
    this.params.get('view') === 'swipe' ? 'swipe' : 'list',
  );
  /** The tags a right swipe adds. They stay while the page is open, in both views (L2-408). */
  protected readonly swipeTags = signal<readonly string[]>([]);
  /** The card Swipe starts on, when coming back from that event's page (L2-402). */
  protected readonly swipeFrom = this.restoring?.event ?? null;
  private readonly tagsApi = inject(TagsApi);
  protected readonly inline = inject(InlineImages);
  /** Whether the server can make pictures. Without it no row or card offers one (L2-410). */
  protected readonly canGenerate = computed(() => !!this.list.api.session()?.imageGeneration);
  /** One picture from the event's drafted prompt, kept as the event's cover. The list is not read again. */
  protected readonly imageSource: InlineSource = {
    make: async (prompt) => (await this.list.api.generate('event', prompt, 1))[0],
    keep: async (id, picture) =>
      this.list.update(await this.list.api.addGenerated(id, picture.id, true)),
  };
  protected readonly saveTags = (id: string, tags: readonly string[]) =>
    this.tagsApi.save('event', id, tags);
  protected readonly search = new EventSearch('events', this.list.query);
  private readonly tabs = [
    { label: 'All', key: '', has: () => true },
    { label: 'Needs images', key: 'needs-images', has: (row: Row) => !!row.issue },
    { label: 'Score review', key: 'score-review', has: (row: Row) => row.score.proposed !== null },
    { label: 'Drafts', key: 'drafts', has: (row: Row) => !row.event.published },
  ];
  protected readonly filter = signal(
    Math.max(
      0,
      this.tabs.findIndex((tab) => tab.key === this.params.get('show')),
    ),
  );
  private readonly data = computed(() =>
    this.list.source.hasValue() ? this.list.source.value() : undefined,
  );
  protected readonly activities = computed(() => this.data()?.activities ?? []);
  protected readonly areas = computed(() => this.data()?.areas ?? []);
  /** The day each event's source last listed it, such as "Dec 15", with the year when it is not this one (L2-390). */
  protected readonly checked = computed(() => {
    const data = this.data();
    const year = data?.today?.slice(0, 4);
    const days: Record<string, string> = {};
    for (const [id, { lastChecked }] of Object.entries(data?.facts ?? {}))
      if (lastChecked)
        days[id] = formatDate(
          lastChecked,
          lastChecked.startsWith(year + '-') ? 'MMM d' : 'MMM d, y',
          'en',
        );
    return days;
  });

  /** Each tagged event's tags, by event ID (L2-394). */
  protected readonly tagsOf = computed(() => {
    const tags: Record<string, string[]> = {};
    for (const [id, facts] of Object.entries(this.data()?.facts ?? {}))
      if (facts.tags?.length) tags[id] = facts.tags;
    for (const [id, saved] of Object.entries(this.retagged()))
      if (saved.length) tags[id] = saved;
      else delete tags[id];
    return tags;
  });

  protected readonly none: readonly string[] = [];
  private readonly injector = inject(Injector);
  /** The event whose Tags field is open in its row (L2-406). One at a time. */
  protected readonly tagging = signal<string | null>(null);
  protected editTags(id: string, item: HTMLElement) {
    this.tagging.set(id);
    afterNextRender(() => item.querySelector<HTMLElement>('[role="combobox"]')?.focus(), {
      injector: this.injector,
    });
  }
  protected doneTagging(item: HTMLElement) {
    this.tagging.set(null);
    afterNextRender(() => item.querySelector<HTMLElement>('.retag')?.focus(), {
      injector: this.injector,
    });
  }
  /**
   * Keeps the tags as stored in the list itself, so the row, the Tags filter and a query by tag see them at once,
   * without reading the list again and losing its place (L2-406).
   */
  protected retag(id: string, tags: string[]) {
    this.retagged.update((all) => ({ ...all, [id]: tags }));
    this.list.source.update((data) => {
      const facts = data?.facts?.[id];
      return data && facts ? { ...data, facts: { ...data.facts, [id]: { ...facts, tags } } } : data;
    });
  }
  /** Tags saved from a row, for an event the list holds no facts for. */
  private readonly retagged = signal<Record<string, string[]>>({});

  constructor() {
    const location = inject(Location);
    this.list.query.set(this.params.get('q') ?? '');
    const query = this.params.get('query');
    if (query) {
      this.search.mode.set('Query');
      this.search.edit(query);
      this.search.applyFilter(query);
    }
    // An address that names tags alone, such as a link from the Tags page, becomes tag conditions (L2-394).
    const asked = tagsAsked(this.params);
    if (!query && (asked.must.length || asked.not.length)) this.search.setTags(asked);
    effect(() =>
      this.search.today.set(
        this.data()?.today ??
          new Date().toLocaleDateString('en-CA', { timeZone: 'America/Toronto' }),
      ),
    );
    this.remember(location);
    // Keep focus and scroll position while typing. A router navigation would scroll to the top.
    effect(() => {
      const view = this.router.createUrlTree(['/events'], {
        queryParamsHandling: 'merge',
        queryParams: {
          show: this.tabs[this.filter()].key || null,
          view: this.view() === 'swipe' ? 'swipe' : null,
          q: this.list.query() || null,
          query: this.search.applied().text || null,
          ...tagParams(this.search.tagChoice()),
        },
      });
      location.replaceState(this.router.serializeUrl(view), '', location.getState());
    });
  }

  /**
   * Remember the list as it is when one of its events opens, and put it back when the list opens
   * at the same address again, by "< Events" or the browser's Back (L2-402).
   */
  private remember(location: Location) {
    const injector = inject(Injector);
    const settled = signal(false);
    this.router.events.pipe(takeUntilDestroyed()).subscribe((event) => {
      // The router scrolls to the top once the list has opened.
      if (event instanceof Scroll) settled.set(true);
      const opened =
        event instanceof NavigationStart &&
        /^\/events\/([^/?#]+)\/(?:images|score|details)\b/.exec(event.url);
      if (opened) {
        const event = decodeURIComponent(opened[1]);
        this.returns.leave({
          url: location.path(),
          event,
          scroll: window.scrollY,
          top: this.virtual.top(event),
        });
      }
    });
    effect(() => {
      const place = this.restoring;
      if (!place || !settled() || !this.list.source.hasValue()) return;
      afterNextRender(
        () => {
          this.restoring = null;
          window.scrollTo({ top: place.scroll, behavior: 'instant' });
          // Rows are measured again as they render, so the event may sit elsewhere: bring it into view.
          if (this.view() === 'list') this.virtual.reveal(place.event, place.top);
        },
        { injector },
      );
    });
  }

  private readonly items = computed(() => {
    const data = this.data();
    return this.list.matches().map((row) => {
      const event = row.event;
      const facts = data?.facts?.[event.id];
      return {
        ...event,
        row,
        score: row.score.number,
        photo: row.cover?.src ?? null,
        facts: facts && {
          ...facts,
          date: event.isoDate,
          organiser: event.organiser,
          checkedAt: this.search.today(),
          distance: null,
          driveMinutes: null,
          reason: null,
        },
      };
    });
  });
  protected readonly tabItems = computed(() =>
    this.items().filter((item) => this.tabs[this.filter()].has(item.row)),
  );
  /** The events every condition lets through, on any tab. */
  protected readonly shown = computed(() => this.search.applied().run(this.items(), () => false));
  private readonly matches = computed(() => this.shown().map((item) => item.row));
  /** The event whose kind "Hide similar" is hiding (L2-404). */
  protected readonly hiding = signal<Row | null>(null);
  protected readonly hidingItem = computed(
    () => this.items().find((item) => item.row === this.hiding()) ?? null,
  );
  protected readonly filters = computed(() =>
    this.tabs.map((tab) => ({
      label: tab.label,
      count: this.list.source.hasValue() ? this.matches().filter(tab.has).length : undefined,
    })),
  );
  protected readonly results = computed(() => this.matches().filter(this.tabs[this.filter()].has));
  protected readonly narrowed = computed(
    () => !!(this.list.query() || this.filter() || this.search.applied().terms.length),
  );
  protected readonly found = computed(() =>
    this.narrowed() ? eventsFound(this.results().length) : '',
  );
  private readonly loaded = computed(() => this.list.source.hasValue());
  /**
   * What the list is narrowed by, and how many events it holds. A change deals a new deck; a saved
   * tag or image does not (L2-407).
   */
  private readonly deckKey = computed(() =>
    JSON.stringify([
      this.list.query(),
      this.filter(),
      this.search.applied().text,
      this.list.rows().length,
    ]),
  );
  /** The deck as dealt: the matches when the search, the filters or the tab last changed. */
  protected readonly deckIds = computed(() => {
    this.deckKey();
    return this.loaded() ? untracked(() => this.results().map((row) => row.event.id)) : [];
  });
  /** Every event as a card, as it is now. */
  protected readonly swipeItems = computed(() => {
    const tags = this.tagsOf();
    return new Map(
      this.list.rows().map((row): [string, SwipeItem] => {
        const event = row.event;
        return [
          event.id,
          {
            id: event.id,
            title: event.title,
            image: row.cover ? { src: row.cover.src, alt: row.cover.alt } : null,
            lines: [
              { icon: 'calendar', text: `${event.day} ${event.date} · ${event.time}` },
              { icon: 'map-pin', text: event.venue },
            ],
            tags: tags[event.id] ?? this.none,
            status: { label: event.published ? 'Published' : 'Draft', on: event.published },
            site: /^https?:\/\//i.test(event.url ?? '') ? event.url! : null,
            details: ['/events', event.id, 'details'],
            prompt: imagePrompt(event),
          },
        ];
      }),
    );
  });
  protected readonly prompt = imagePrompt;
  /** List and Swipe change places with a fade where the browser can, and at once with reduced motion (L2-411). */
  protected show(view: 'list' | 'swipe') {
    if (view === this.view()) return;
    // An unsaved preview does not follow into the other view (L2-410 criterion 7).
    this.inline.clear();
    const page = document as Document & { startViewTransition?: (change: () => void) => unknown };
    if (page.startViewTransition && !matchMedia('(prefers-reduced-motion: reduce)').matches)
      page.startViewTransition(() => {
        this.view.set(view);
        this.changes.detectChanges();
      });
    else this.view.set(view);
  }
  private readonly changes = inject(ChangeDetectorRef);
  /** Every match in one list, with only the rows near the screen in the page (L2-403). */
  private readonly rowList = viewChild<ElementRef<HTMLElement>>('rows');
  protected readonly virtual = new VirtualRows(this.results, (row) => row.event.id, this.rowList);
  private readonly tools = viewChild.required(EventSearchTools);
  protected clear() {
    this.tools().reset();
    this.list.query.set('');
    this.filter.set(0);
  }
  protected choose(row: Row, action: number) {
    const view = (['images', 'score', 'details'] as const)[action];
    if (view) void this.router.navigate(['/events', row.event.id, view]);
    else if (action === 3) this.hiding.set(row);
    else this.pending.set(row);
  }
  protected hide(titles: string[]) {
    this.hiding.set(null);
    const before = this.search.hiddenTitles();
    this.search.hideTitles(titles);
    const n = titles.length;
    this.feedback().show(
      `Hid ${n} ${n === 1 ? 'title' : 'titles'}. Remove the chip to bring them back.`,
      'Undo',
      () => this.search.setHiddenTitles(before),
    );
  }
  protected updated() {
    this.feedback().show(
      'Home page updated. Visitors see the new event now.',
      'View',
      () => void this.router.navigateByUrl('/home-page'),
    );
  }
}
