import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  linkedSignal,
  signal,
  viewChild,
} from '@angular/core';
import { Discover } from '../discover/discover';
import { DecimalPipe, formatDate, NgTemplateOutlet } from '@angular/common';
import { OutingsClient, SharingClient, type Day } from '@oggio/api';
import {
  Button,
  ConfidenceMeter,
  confidenceLevel,
  ContainerGridStack,
  DatePicker,
  DayList,
  DayPanel,
  type DayPreview,
  Dialog,
  EmptyState,
  EventCard,
  Icon,
  InlineMessage,
  Link,
  ListingSource,
  PageHeading,
  Panel,
  ShareLink,
  Tabs,
  type ConfidenceLevel,
  NotInterestedButton,
} from '@oggio/components';

function preview(day: Day, index: number): DayPreview {
  const pick = day.picks[0];
  return {
    isoDate: day.date,
    optionCount: day.optionCount,
    name: ['Today', 'Tomorrow'][index] ?? formatDate(day.date, 'EEEE', 'en'),
    date: formatDate(day.date, 'EEE d', 'en'),
    pick: pick && [pick.title, pick.venue].filter(Boolean).join(', '),
    note: pick ? undefined : day.optionCount ? 'More nearby options' : 'Nothing fits yet',
    confidence: confidenceLevel(day.confidence),
    tag: pick?.afterPlan ? 'After ' + pick.afterPlan : undefined,
    eventId: pick?.id,
    score: pick?.score,
  };
}

@Component({
  selector: 'og-forecast',
  imports: [
    Discover,
    NotInterestedButton,
    DecimalPipe,
    EmptyState,
    NgTemplateOutlet,
    PageHeading,
    Panel,
    ShareLink,
    ContainerGridStack,
    DatePicker,
    DayPanel,
    ListingSource,
    Button,
    InlineMessage,
    Tabs,
    EventCard,
    DayList,
    ConfidenceMeter,
    Dialog,
    Icon,
    Link,
  ],
  styleUrl: './forecast.scss',
  templateUrl: './forecast.html',
})
export class Forecast {
  protected readonly ranges = [{ label: 'Next 7 days' }, { label: 'Next 30 days' }];
  /** L2-043: what each confidence level means, in the dialog and beside the week from XL. */
  protected readonly levels: readonly { level: ConfidenceLevel; text: string }[] = [
    {
      level: 'verified',
      text: "The organiser's listing was checked again today and it fits everyone's plans.",
    },
    {
      level: 'likely',
      text: 'Listed recently and a good fit, but not yet checked again for that day.',
    },
    { level: 'early', text: 'An early look from listings further out. Expect it to change.' },
  ];
  protected readonly sharing = inject(SharingClient);
  protected readonly range = signal(0);
  protected readonly browsing = linkedSignal<number, string | null>({
    source: this.range,
    computation: () => null,
  });
  protected readonly count = computed(() => (this.range() === 0 ? 7 : 30));
  protected readonly schedule = inject(OutingsClient).forecast(
    this.count,
    () => this.browsing() !== null,
  );
  protected readonly days = this.schedule.resource;
  protected readonly listings = inject(OutingsClient).discovery(() =>
    this.browsing() === null ? undefined : this.count(),
  );
  protected readonly week = computed(() =>
    this.days.hasValue() ? this.days.value().map(preview) : [],
  );
  protected readonly total = computed(() =>
    this.week().reduce((sum, d) => sum + (d.optionCount ?? 0), 0),
  );
  protected readonly empty = computed(() => this.week().every((day) => !day.pick));
  protected readonly awaiting = computed(
    () => this.days.hasValue() && !!this.days.value()[0]?.awaitingSources,
  );
  protected readonly month = computed(() =>
    (this.days.hasValue() ? this.days.value() : []).map((day) => {
      const date = formatDate(day.date, 'EEEE d MMMM', 'en');
      const confidence = confidenceLevel(day.confidence);
      return {
        date: day.date,
        optionCount: day.optionCount,
        label: date + ': ' + day.confidence,
        confidence,
        preview: {
          date,
          confidence,
          pick: day.picks[0]?.title,
          eventId: day.picks[0]?.id,
          score: day.picks[0]?.score,
        },
        picks: day.picks,
      };
    }),
  );
  protected readonly selected = linkedSignal(() => this.month()[0]?.date ?? '');
  protected readonly detail = computed(() => this.month().find((d) => d.date === this.selected()));
  protected readonly period = computed(() => {
    const days = this.month();
    if (!days.length) return '';
    return [days[0], days[days.length - 1]]
      .map((day) => formatDate(day.date, 'd MMMM', 'en'))
      .join(' to ');
  });
  protected readonly explaining = signal(false);
  protected readonly browse = viewChild<Button>('browse');
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');
  private readonly injector = inject(Injector);

  constructor() {
    void this.sharing.check();
  }

  protected closeSearch() {
    this.browsing.set(null);
    // The last outing can leave while the search is open, and its button with it.
    afterNextRender(() => (this.browse() ?? this.title().nativeElement).focus(), {
      injector: this.injector,
    });
  }
}
