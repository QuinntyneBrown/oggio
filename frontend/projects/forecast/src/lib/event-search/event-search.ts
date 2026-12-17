import {
  afterRenderEffect,
  Component,
  computed,
  effect,
  ElementRef,
  input,
  linkedSignal,
  model,
  output,
  resource,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { form, FormField, maxLength } from '@angular/forms/signals';
import {
  Announcement,
  Button,
  Chip,
  DatePicker,
  FormField as Field,
  Icon,
  InlineMessage,
  Panel,
  Select,
  TextField,
  type Choice,
} from '@oggio/components';
import { everyMinute } from '../every-minute';
import { SearchResults } from '../search-results/search-results';
import { dateLabel } from '../search/date-label';
import type { SearchEvent, SearchRequest, SearchResult } from '../search/event-index';
import { addDays, emptyFilters, periods, sortOrders } from '../search/intent';
import { askOnDevice } from '../search/prompt-search';
import { SearchEngine } from '../search/search-engine';
import { prioritize } from '../search/search-tools';
import { topics } from '../search/topics';

/** What there is to search: a household's outings for 7 or 30 days, or every event in an area. */
export interface SearchWindow {
  /** When the server read the events, in their own time. The search starts on that day. */
  asOf: string;
  timeZone: string;
  /** Soonest first. */
  events: SearchEvent[];
  /** Without it, the search runs to the last event. */
  days?: number;
  /** Given only when there is a home to travel from. */
  travel?: string;
  travelLimit?: number;
}

interface Found extends SearchResult {
  /** The numbers in `ids` point into these events. */
  events: SearchEvent[];
}

const sentence = (text: string) => text[0].toUpperCase() + text.slice(1);

/**
 * Searches, filters and orders events on this device (L2-283). Ahead uses it for a household's
 * outings and Explore for an area. It asks for nothing and sends nothing.
 */
@Component({
  imports: [
    Announcement,
    Button,
    Chip,
    DatePicker,
    DecimalPipe,
    Field,
    FormField,
    Icon,
    InlineMessage,
    Panel,
    SearchResults,
    Select,
    TextField,
  ],
  selector: 'og-event-search',
  styleUrl: './event-search.scss',
  templateUrl: './event-search.html',
})
export class EventSearch {
  readonly window = input.required<SearchWindow>();
  /** The parent owns these, so a search outlives the events it was typed for. */
  readonly filters = model(emptyFilters());
  readonly kind = input<'outing' | 'event'>('outing');
  /** The day the events were read on is over, so the first ones are out of date. */
  readonly dayEnded = output<void>();

  protected readonly fields = form(this.filters, (path) => maxLength(path.query, 240));
  protected readonly first = computed(() => this.window().asOf.slice(0, 10));
  protected readonly last = computed(() => {
    const { days, events } = this.window();
    const last = days
      ? addDays(this.first(), days - 1)
      : (events.at(-1)?.start.slice(0, 10) ?? this.first());
    return last > this.first() ? last : this.first();
  });
  private readonly days = computed(
    () => Math.round((Date.parse(this.last()) - Date.parse(this.first())) / 86_400_000) + 1,
  );
  // The response is the time authority. Advance its clock without assuming that the device lives
  // in the same zone or that its own clock is right.
  private readonly tick = signal(Date.now());
  private readonly received = computed(() => (this.window(), Date.now()));
  private readonly now = computed(
    () => Date.parse(this.window().asOf) + Math.max(0, this.tick() - this.received()),
  );
  private readonly engine = computed(
    () => new SearchEngine(this.window().events, this.first(), this.days()),
  );

  protected readonly periodChoices: Choice[] = periods.map((value) => ({
    value,
    label: sentence(value),
  }));
  protected readonly topicChoices = computed((): Choice[] =>
    topics.map((value) => {
      const count = (this.counts().get(value) ?? 0).toLocaleString('en-CA');
      return { value, label: `${value} (${count})` };
    }),
  );
  protected readonly sortChoices = computed((): Choice[] =>
    sortOrders.filter((order) => !order.fromHome || this.window().travel),
  );
  protected readonly expanded = signal(
    typeof matchMedia === 'function' && matchMedia('(min-width: 48rem)').matches,
  );
  protected readonly activeFilters = computed(() => {
    const { day, period, topic, free, near, sort } = this.filters();
    return [
      day && dateLabel(day, this.first()),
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
  protected readonly result = resource({
    params: () => ({
      engine: this.engine(),
      filters: this.filters(),
      suggestion: this.suggestion(),
    }),
    loader: async ({ params, abortSignal }): Promise<Found> => {
      const matches = await params.engine.search(
        {
          filters: params.filters,
          refinement: params.suggestion?.refinement,
          now: untracked(this.now),
        },
        abortSignal,
      );
      return {
        events: params.engine.events,
        ...(params.filters.sort === 'variety'
          ? prioritize(matches, params.suggestion?.priority)
          : matches),
      };
    },
  });
  /** The last answer stays until the next one is ready, so the list doesn't blink as someone types. */
  protected readonly found = linkedSignal<{ next?: Found; failed: boolean }, Found | undefined>({
    source: () => ({
      next: this.result.hasValue() ? this.result.value() : undefined,
      failed: !!this.result.error(),
    }),
    computation: ({ next, failed }, previous) => next ?? (failed ? undefined : previous?.value),
  });
  private readonly counts = computed(
    () => new Map(this.found()?.counts.map(({ name, count }) => [name, count])),
  );

  private readonly outcome = viewChild.required<ElementRef<HTMLElement>>('outcome');
  /** The words of the search outcome as shown, so what is read cannot differ from them. */
  protected readonly spoken = signal('');

  constructor() {
    afterRenderEffect({
      read: () => {
        const outcome = this.outcome().nativeElement;
        // These decide the words.
        this.assistant.status();
        this.found();
        this.spoken.set((outcome.innerText ?? outcome.textContent ?? '').trim());
      },
    });
    effect((onCleanup) => {
      const engine = this.engine();
      onCleanup(() => engine.close());
    });
    // A day that these events no longer cover would hide them all.
    effect(() => {
      const { day } = untracked(this.filters);
      if (day && (day < this.first() || day > this.last())) this.setDay('');
    });
    everyMinute(() => this.checkTime());
  }

  private checkTime() {
    this.tick.set(Date.now());
    const now = this.now();
    if (this.localDay(now) !== this.first()) this.dayEnded.emit();
    // Checking only the time keeps the cards, the place in the list and the keyboard focus, while
    // an event that has just ended leaves.
    else if ((this.found()?.validUntil ?? Infinity) <= now) this.result.reload();
  }

  private localDay(instant: number) {
    const parts = new Intl.DateTimeFormat('en', {
      timeZone: this.window().timeZone,
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }).formatToParts(instant);
    return ['year', 'month', 'day']
      .map((key) => parts.find((part) => part.type === key)?.value)
      .join('-');
  }

  protected setDay(day: string) {
    this.filters.update((filters) => ({ ...filters, day }));
  }

  protected askOrCancel() {
    if (this.assistant.isLoading() || this.suggestion()) return this.ask.set(undefined);
    const request = { filters: this.filters(), now: this.now() };
    this.ask.set({ request, engine: this.engine(), days: this.days() });
  }

  protected toggle(key: 'free' | 'near') {
    this.filters.update((value) => ({ ...value, [key]: !value[key] }));
  }

  protected reset() {
    this.filters.set(emptyFilters());
  }
}
