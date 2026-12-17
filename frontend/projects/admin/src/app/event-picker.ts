import { EventResult } from './event-result';
import { AskEvents } from './ask-events';
import { SavedSearches } from './saved-searches';
import { EventSearch } from './event-search';
import {
  afterRenderEffect,
  Component,
  computed,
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
import { Alert, Announcement, Button, Dialog, Icon, TextField } from '@oggio/components';
import { CarouselsApi, type PickedEvent } from './carousels-api';
import { CarouselEvent } from './carousel-event';
import { LoadState } from './load-state';
import { eventsFound } from './catalogue';

@Component({
  imports: [
    SavedSearches,
    AskEvents,
    EventResult,
    RouterLink,
    Alert,
    Announcement,
    Button,
    CarouselEvent,
    Dialog,
    Icon,
    LoadState,
    TextField,
  ],
  selector: 'og-event-picker',
  host: { '(window:resize)': 'resize()' },
  styleUrl: './event-picker.scss',
  templateUrl: './event-picker.html',
})
export class EventPicker {
  readonly chosen = input<PickedEvent[]>([]);
  readonly homeRows = input<ReturnType<typeof eventRow>[]>();
  protected readonly home = computed(() => !!this.homeRows());
  protected readonly heading = computed(() => (this.home() ? 'Choose event' : 'Add events'));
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
  protected readonly orders = [
    'startTime ASC',
    'startTime DESC',
    'price ASC',
    'price DESC',
    'occasion DESC',
    'score DESC',
    'driveMinutes ASC',
    'title ASC',
  ];
  protected readonly wide = signal(matchMedia('(min-width: 992px)').matches);
  protected resize() {
    this.wide.set(matchMedia('(min-width: 992px)').matches);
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
  /** What is wrong with the postal code, in words. */
  protected readonly place = signal('');
  protected near(input: HTMLInputElement) {
    const ok = this.search.near(input.value);
    this.place.set(ok ? '' : 'Enter a postal code, such as M5V 2T6.');
    if (!ok) input.focus();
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
  protected readonly results = resource({
    params: () =>
      this.open()
        ? { q: this.search.quick().trim(), from: this.search.applied().origin }
        : undefined,
    loader: ({ params }) => this.api.events(params.q, params.from),
  });
  protected readonly filtered = computed(() =>
    this.results.hasValue()
      ? this.search
          .applied()
          .run(this.results.value(), (item) =>
            this.home() ? this.byId().get(item.id)?.reason === '' : item.facts?.reason === null,
          )
      : [],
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
    this.place.set('');
    this.search.switch('Filters');
    this.search.clear();
    this.open.set(true);
  }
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
