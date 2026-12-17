import { EventFilters } from './event-filters';
import { EventResult } from './event-result';
import { AskEvents } from './ask-events';
import { SavedQueries } from './saved-queries';
import { EventSearch } from './event-search';
import {
  afterRenderEffect,
  Component,
  computed,
  effect,
  type ElementRef,
  inject,
  input,
  linkedSignal,
  output,
  resource,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import type { eventRow } from './models';
import { Announcement, Button, Dialog, Icon, TextField } from '@oggio/components';
import { CarouselsApi, type PickedEvent } from './carousels-api';
import { CarouselEvent } from './carousel-event';
import { LoadState } from './load-state';
import { eventsFound } from './catalogue';
import type { Field } from './event-query';

@Component({
  imports: [
    SavedQueries,
    AskEvents,
    EventFilters,
    EventResult,
    RouterLink,
    Announcement,
    Button,
    CarouselEvent,
    Dialog,
    Icon,
    LoadState,
    TextField,
  ],
  selector: 'og-event-picker',
  styleUrls: ['./event-picker.scss', './event-rows.scss'],
  templateUrl: './event-picker.html',
})
export class EventPicker {
  readonly chosen = input<PickedEvent[]>([]);
  readonly homeRows = input<ReturnType<typeof eventRow>[]>();
  protected readonly home = computed(() => !!this.homeRows());
  protected readonly byId = computed(
    () => new Map(this.homeRows()?.map((row) => [row.event.id, row])),
  );
  protected readonly qualifying = computed(() =>
    this.results.hasValue()
      ? this.filtered().filter((item) => item.facts?.reason === null).length
      : 0,
  );
  protected readonly ready = computed(() =>
    this.results.hasValue()
      ? this.filtered().filter((item) => this.byId().get(item.id)?.reason === '').length
      : 0,
  );
  readonly title = input('');
  readonly note = input('');
  readonly added = output<PickedEvent[]>();
  private readonly api = inject(CarouselsApi);
  private readonly trigger = viewChild<Button>('trigger');
  /** On Home page the opener sits inside the search field. */
  private readonly opener = viewChild<ElementRef<HTMLButtonElement>>('opener');
  protected readonly open = signal(false);
  protected readonly search = new EventSearch();
  protected readonly modes = [
    { name: 'Filters', icon: 'sliders' },
    { name: 'Query', icon: 'code' },
    { name: 'Ask', icon: 'sparkles' },
  ] as const;
  protected readonly orders = [
    ['startTime ASC', 'Soonest first'],
    ['startTime DESC', 'Latest first'],
    ['score DESC', 'Highest score'],
    ['price ASC', 'Lowest price'],
    ['price DESC', 'Highest price'],
    ['occasion DESC', 'Most memorable'],
    ['driveMinutes ASC', 'Shortest drive'],
    ['title ASC', 'Title A–Z'],
  ] as const;
  /** An order written by hand that Sort has no name for. */
  protected readonly custom = computed(
    () => !this.orders.some(([order]) => order === this.search.applied().order),
  );
  protected readonly columns = [
    '',
    '',
    'Event',
    'When',
    'Travel',
    'Ages',
    'Price',
    'Category',
    'Score',
  ];
  protected readonly examples = [
    'Free things for under-5s today',
    'Art or music within 20 minutes, under $10',
    'Best-rated events in Toronto',
    'Evening events for older children',
    'Verified events, closest first',
  ];
  protected readonly eligible = (item: PickedEvent) =>
    this.home() ? this.byId().get(item.id)?.reason === '' : item.facts?.reason === null;
  /** What the filters list. The last answer stays while the next one loads. */
  protected readonly all = linkedSignal<PickedEvent[] | undefined, PickedEvent[]>({
    source: () => (this.results.hasValue() ? this.results.value() : undefined),
    computation: (found, last) => found ?? last?.value ?? [],
  });
  /** The day filters count from: the server's, or Toronto's by this clock. */
  private readonly today = effect(() =>
    this.search.today.set(
      this.all()[0]?.facts?.checkedAt.slice(0, 10) ??
        new Date().toLocaleDateString('en-CA', { timeZone: 'America/Toronto' }),
    ),
  );

  /** Below LG the filters cover the results until they are put away. */
  protected readonly sheet = signal(false);
  private readonly rail = viewChild<ElementRef<HTMLElement>>('rail');
  private readonly filters = viewChild<ElementRef<HTMLElement>>('filters');
  protected openSheet() {
    this.sheet.set(true);
    const rail = this.rail()?.nativeElement;
    // Shown by the next render, and focus cannot land on it before.
    setTimeout(() => {
      rail?.scrollIntoView({ block: 'start' });
      rail?.focus({ preventScroll: true });
    });
  }
  protected closeSheet() {
    this.sheet.set(false);
    setTimeout(() => this.filters()?.nativeElement.focus());
  }
  protected change(mode: 'Filters' | 'Query' | 'Ask') {
    this.sheet.set(false);
    this.search.switch(mode);
    this.rail()?.nativeElement.scrollTo({ top: 0 });
  }
  private readonly editor = viewChild<ElementRef<HTMLTextAreaElement>>('editor');
  protected insert(key: Field) {
    const text = this.search.draft().trimEnd();
    const joined = !text || /(^|[\s(])(AND|OR|NOT)$|\($/i.test(text);
    this.search.edit((text + (joined ? ' ' : ' AND ') + key + ' ').trimStart());
    this.editor()?.nativeElement.focus();
  }
  private readonly asking = viewChild<AskEvents>('asking');
  protected try(example: string) {
    this.asking()?.use(example);
  }
  addQualifying() {
    this.start();
    this.search.apply('eligible = true');
  }
  protected propose(text: string) {
    this.search.switch('Query');
    this.search.edit(text);
  }
  protected applyQuery(editor: HTMLTextAreaElement) {
    if (!this.search.apply()) {
      const offset = this.search.error()?.offset ?? 0;
      editor.focus();
      editor.setSelectionRange(offset, offset + 1);
    }
  }
  protected readonly limit = signal(false);
  protected readonly existing = computed(() => new Set(this.chosen().map((item) => item.id)));
  // Preserve tick order even when a later search hides a chosen row or fails.
  protected readonly pending = signal<PickedEvent[]>([]);
  private readonly thumbs = viewChild<ElementRef<HTMLElement>>('thumbs');
  // The strip scrolls once it is full. Keep the newest choice in view.
  private readonly follow = afterRenderEffect(() => {
    this.pending();
    const strip = this.thumbs()?.nativeElement;
    if (strip) strip.scrollLeft = strip.scrollWidth;
  });
  protected readonly selected = computed(() => new Set(this.pending().map((item) => item.id)));
  /** Asked afresh each time the sheet opens, so it follows the title and note on screen. */
  protected readonly matches = resource({
    params: () =>
      this.open() && this.title().trim()
        ? { title: this.title().trim(), note: this.note() }
        : undefined,
    loader: ({ params }) =>
      this.api.match(
        params.title,
        params.note,
        untracked(this.chosen).map((item) => item.id),
      ),
  });
  /** Filters run on this device. Only other words or another postal code ask the server again. */
  private readonly request = computed(
    () =>
      this.open()
        ? { q: this.search.quick().trim(), from: this.search.applied().origin }
        : undefined,
    { equal: (a, b) => a?.q === b?.q && a?.from === b?.from && !a === !b },
  );
  protected readonly results = resource({
    params: () => this.request(),
    loader: ({ params }) => this.api.events(params.q, params.from),
  });
  protected readonly filtered = computed(() =>
    this.results.hasValue() ? this.search.applied().run(this.results.value(), this.eligible) : [],
  );
  // A catalogue holds thousands of events. Render one page, as the Events screen does.
  protected readonly shown = linkedSignal({
    source: this.filtered,
    computation: () => 30,
  });
  protected readonly visible = computed(() =>
    this.results.hasValue() ? this.filtered().slice(0, this.shown()) : [],
  );
  protected readonly found = computed(() =>
    this.search.quick() && this.results.hasValue() ? eventsFound(this.filtered().length) : '',
  );

  focus() {
    (this.trigger() ?? this.opener()?.nativeElement)?.focus();
  }
  protected start() {
    this.pending.set([]);
    this.limit.set(false);
    this.sheet.set(false);
    this.search.switch('Filters');
    this.search.clear();
    this.open.set(true);
  }
  protected readonly total = computed(() => this.chosen().length + this.pending().length);
  protected readonly full = computed(() => !this.home() && this.total() >= 30);
  protected more() {
    this.shown.update((count) => count + 30);
  }
  protected position(id: string) {
    return this.pending().findIndex((item) => item.id === id) + 1;
  }
  protected clear() {
    this.pending.set([]);
    this.limit.set(false);
  }
  protected remove(id: string) {
    this.pending.update((list) => list.filter((item) => item.id !== id));
    this.limit.set(false);
  }
  protected tick(item: PickedEvent, box: HTMLInputElement) {
    this.limit.set(false);
    if (this.home()) {
      if (this.byId().get(item.id)?.reason === '') this.pending.set([item]);
      return;
    }
    if (!box.checked) this.pending.update((list) => list.filter((row) => row.id !== item.id));
    else if (this.chosen().length + this.pending().length >= 30) {
      box.checked = false;
      this.limit.set(true);
    } else this.pending.update((list) => [...list, item]);
  }
  protected add() {
    this.open.set(false);
    this.added.emit(this.pending());
  }
}
