import {
  afterNextRender,
  afterRenderEffect,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  Injector,
  linkedSignal,
  resource,
  type ResourceRef,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { DecimalPipe, formatDate } from '@angular/common';
import { form, FormField, maxLength } from '@angular/forms/signals';
import { outingRefresh, type DiscoveryWindow } from '@oggio/api';
import {
  Announcement,
  Button,
  Chip,
  FormField as Field,
  Icon,
  InlineMessage,
  Link,
  Panel,
  Select,
  TextField,
  type Choice,
} from '@oggio/components';
import { addDays, emptyFilters, periods, sortOrders } from '../search/intent';
import { askOnDevice } from '../search/prompt-search';
import { prioritize } from '../search/search-tools';
import type { SearchRequest } from '../search/event-index';
import { SearchEngine } from '../search/search-engine';
import { topics } from '../search/topics';
import { WebCalendars } from '../web-calendars/web-calendars';
import type { PublicCollection } from '../web-calendars/calendar-client';
import { SearchResults } from '../search-results/search-results';

const titleCase = (text: string) => text.replace(/(^|\s)\p{L}/gu, (letter) => letter.toUpperCase());
const calendarInterval = (starting?: boolean) => (starting ? 20_000 : 2 * 60 * 60_000);

@Component({
  imports: [
    Announcement,
    Button,
    Chip,
    DecimalPipe,
    Field,
    FormField,
    Icon,
    InlineMessage,
    Link,
    Panel,
    SearchResults,
    Select,
    TextField,
    WebCalendars,
  ],
  selector: 'og-discover',
  styleUrl: './discover.scss',
  templateUrl: './discover.html',
})
export class Discover {
  readonly days = input.required<7 | 30>();
  // Ahead passes the household's outings. Explore works without a household.
  readonly listings = input<ResourceRef<DiscoveryWindow | undefined>>();
  readonly initialDay = input('');
  private readonly heading = viewChild.required<ElementRef<HTMLHeadingElement>>('heading');
  protected readonly deviceZone = Intl.DateTimeFormat().resolvedOptions().timeZone;
  protected readonly filters = signal(emptyFilters());
  protected readonly fields = form(this.filters, (path) => maxLength(path.query, 240));
  private readonly tick = signal(Date.now());
  protected readonly refresh = outingRefresh(() => this.listings()?.reload());

  private readonly injector = inject(Injector);
  protected readonly choosing = signal(false);
  protected readonly external = signal<PublicCollection | undefined>(undefined);
  private readonly moreButton = viewChild<Button, ElementRef<HTMLElement>>('moreButton', {
    read: ElementRef,
  });
  private readonly moreCalendars = viewChild<Button>('moreCalendars');
  protected readonly checking = signal<AbortController | undefined>(undefined);
  protected readonly pageNote = signal('');
  protected readonly canContinue = computed(
    () => !this.choosing() && (!!this.checking() || this.external()?.more?.available(this.tick())),
  );
  protected readonly sources = computed(() =>
    new Intl.ListFormat('en-CA').format(this.external()?.sources ?? []),
  );
  private readonly scheduled = computed(() => {
    const source = this.listings();
    if (!source?.hasValue()) return;
    const data = source.value();
    return { ...data, first: data.asOf.slice(0, 10), received: Date.now() };
  });
  protected readonly window = computed(() => this.external() ?? this.scheduled());
  protected readonly currentTime = computed(() => {
    const data = this.window();
    return data ? Date.parse(data.asOf) + Math.max(0, this.tick() - data.received) : this.tick();
  });
  private readonly engine = computed(() => {
    const data = this.window();
    return data && new SearchEngine(data.events, data.first, data.days);
  });
  protected readonly dayChoices = computed((): Choice[] => {
    const data = this.window();
    if (!data) return [];
    return Array.from({ length: data.days }, (_, index) => {
      const value = addDays(data.first, index);
      return { value, label: formatDate(value, 'EEE, MMM d', 'en') };
    });
  });
  protected readonly periodChoices: Choice[] = periods.map((value) => ({
    value,
    label: titleCase(value),
  }));
  protected readonly topicChoices = computed((): Choice[] =>
    topics.map((value) => ({
      value,
      label: `${titleCase(value)} (${this.counts().get(value) ?? 0})`,
    })),
  );
  protected readonly sortChoices = computed((): Choice[] =>
    sortOrders
      .filter((order) => !order.household || !this.external())
      .map(({ value, label }) => ({ value, label: titleCase(label) })),
  );
  private readonly request = computed(() => {
    const data = this.window();
    if (!data) return;
    return {
      filters: this.filters(),
      now: this.currentTime(),
    };
  });
  protected readonly expanded = signal(
    typeof matchMedia === 'function' && matchMedia('(min-width: 48rem)').matches,
  );
  protected readonly activeFilters = computed(() => {
    const { day, period, topic, free, near, sort } = this.filters();
    return [
      day && formatDate(day, 'EEE, MMM d', 'en'),
      period,
      topic,
      free && 'Free',
      near && '15 min',
      sort !== 'variety' && sortOrders.find((order) => order.value === sort)?.label,
    ]
      .filter(Boolean)
      .join(' · ');
  });
  private readonly ask = linkedSignal<
    object,
    { engine: SearchEngine; request: SearchRequest; days: number } | undefined
  >({
    source: () => ({ filters: this.filters(), engine: this.engine() }),
    computation: () => undefined,
  });
  protected readonly assistant = resource({
    params: this.ask,
    loader: ({ params, abortSignal }) =>
      askOnDevice(params.engine, params.request, params.days, abortSignal),
  });
  protected readonly suggestion = computed(() => {
    const answer = this.assistant.hasValue() && this.assistant.value();
    return answer && answer.status === 'matched' ? answer.suggestion : undefined;
  });
  protected readonly search = computed(() => {
    const engine = this.engine();
    return engine && { engine, filters: this.filters(), suggestion: this.suggestion() };
  });
  protected readonly result = resource({
    params: this.search,
    loader: async ({ params, abortSignal }) => {
      const matches = await params.engine.search(
        {
          filters: params.filters,
          refinement: params.suggestion?.refinement,
          now: untracked(this.currentTime),
        },
        abortSignal,
      );
      return params.filters.sort === 'variety'
        ? prioritize(matches, params.suggestion?.priority)
        : matches;
    },
  });
  protected readonly counts = computed(() => {
    const buckets = this.result.hasValue() ? this.result.value().counts : [];
    return new Map(buckets.map(({ name, count }) => [name, count]));
  });

  private readonly outcome = viewChild<ElementRef<HTMLElement>>('outcome');
  /** The words of the search outcome as shown, so what is read cannot differ from them. */
  protected readonly spoken = signal('');

  constructor() {
    afterRenderEffect({
      read: () => {
        const outcome = this.outcome()?.nativeElement;
        // These decide the words.
        this.assistant.status();
        this.result.status();
        this.window();
        this.choosing();
        this.spoken.set((outcome?.innerText ?? outcome?.textContent ?? '').trim());
      },
    });
    afterNextRender(() => {
      if (this.listings()) this.heading().nativeElement.focus();
    });
    effect((onCleanup) => {
      const engine = this.engine();
      onCleanup(() => engine?.close());
    });
    const refresh = () => this.checkTime();
    effect((onCleanup) => {
      if (!this.external() && this.scheduled()?.awaitingCalendars) {
        const startup = setTimeout(refresh, 20_050);
        onCleanup(() => clearTimeout(startup));
      }
    });
    const timer = setInterval(refresh, 60_000);
    document.addEventListener('visibilitychange', refresh);
    inject(DestroyRef).onDestroy(() => {
      this.checking()?.abort();
      clearInterval(timer);
      document.removeEventListener('visibilitychange', refresh);
    });
  }

  // The response is the time authority. Advance its clock without assuming the
  // device lives in the same zone or that its wall clock is set correctly.
  private checkTime() {
    if (document.hidden) return;
    const now = Date.now();
    this.tick.set(now);
    const data = this.window();
    if (!data || this.listings()?.isLoading()) return;
    const instant = this.currentTime();
    const parts = new Intl.DateTimeFormat('en', {
      timeZone: data.timeZone,
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }).formatToParts(instant);
    const today = ['year', 'month', 'day']
      .map((key) => parts.find((part) => part.type === key)?.value)
      .join('-');
    if (today !== data.first || instant >= (this.external()?.expiresAt ?? Infinity)) {
      if (this.external()) this.switchCalendar();
      else this.refresh.request();
      return;
    }
    const interval = calendarInterval(this.scheduled()?.awaitingCalendars);
    if (!this.external() && now - data.received >= interval) {
      this.refresh.request();
      return;
    }
    // A time-only recheck preserves the existing cards, pagination and keyboard
    // focus while the worker removes a listing whose departure just passed.
    if (this.result.hasValue() && (this.result.value().validUntil ?? Infinity) < instant)
      this.result.reload();
  }

  ngOnInit() {
    this.filters.set(emptyFilters(this.initialDay()));
    this.choosing.set(!this.listings());
  }

  protected switchCalendar(next?: PublicCollection) {
    this.stopChecking();
    this.pageNote.set('');
    this.choosing.set(!next);
    this.refresh.cancel();
    const previous = this.external();
    this.external.set(next);
    this.tick.set(Date.now());
    if (previous && !next) this.checkTime();
    this.filters.update((filters) => ({
      ...filters,
      day: '',
      near: false,
      sort: filters.sort === 'near' ? 'variety' : filters.sort,
    }));
    afterNextRender(() => this.heading().nativeElement.focus(), { injector: this.injector });
  }

  private stopChecking() {
    this.checking()?.abort();
    this.checking.set(undefined);
  }

  protected closeCalendars() {
    this.choosing.set(false);
    this.moreCalendars()?.focus();
  }

  protected toggleCalendars() {
    this.stopChecking();
    this.pageNote.set('');
    this.choosing.update((visible) => !visible);
  }

  protected async nextPage() {
    if (this.checking()) {
      this.stopChecking();
      this.pageNote.set('Stopped checking. Your results are unchanged.');
      return;
    }
    this.checkTime();
    const current = this.external();
    if (!current?.more || !this.canContinue()) return;
    const controller = new AbortController();
    this.checking.set(controller);
    this.pageNote.set('Checking the next page on Togather…');
    try {
      const next = await current.more.load(controller.signal);
      this.checkTime();
      if (controller.signal.aborted || this.external() !== current) return;
      const focused = this.moreButton()?.nativeElement.contains(document.activeElement);
      this.external.set(next);
      const count = next.events.length - current.events.length;
      this.pageNote.set(
        count
          ? 'Added ' + count + (count === 1 ? ' listing.' : ' listings.')
          : 'No new listings on that page.',
      );
      if (!next.more && focused)
        afterNextRender(() => this.heading().nativeElement.focus(), { injector: this.injector });
    } catch {
      if (!controller.signal.aborted) {
        this.tick.set(Date.now());
        this.pageNote.set(
          'Couldn’t load the next page. Your existing results are still available.',
        );
        if (
          !current.more.available(this.tick()) &&
          this.moreButton()?.nativeElement.contains(document.activeElement)
        )
          afterNextRender(() => this.heading().nativeElement.focus(), { injector: this.injector });
      }
    } finally {
      if (this.checking() === controller) this.checking.set(undefined);
    }
  }

  protected askOrCancel() {
    if (this.assistant.isLoading() || this.suggestion()) {
      this.ask.set(undefined);
      return;
    }
    const request = this.request();
    const engine = this.engine();
    if (request && engine) this.ask.set({ request, engine, days: this.days() });
  }

  protected toggle(key: 'free' | 'near') {
    this.filters.update((value) => ({ ...value, [key]: !value[key] }));
  }

  protected reset() {
    this.filters.set(emptyFilters());
  }
}
