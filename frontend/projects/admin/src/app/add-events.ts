import {
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  output,
  resource,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { Alert, Announcement, Button, Dialog, TextField } from '@oggio/components';
import { CarouselsApi, type PickedEvent } from './carousels-api';
import { CarouselEvent } from './carousel-event';
import { LoadState } from './load-state';
import { eventsFound } from './catalogue';

@Component({
  imports: [Alert, Announcement, Button, CarouselEvent, Dialog, LoadState, TextField],
  selector: 'og-add-events',
  styleUrl: './add-events.scss',
  templateUrl: './add-events.html',
})
export class AddEvents {
  readonly chosen = input.required<PickedEvent[]>();
  readonly title = input('');
  readonly note = input('');
  readonly added = output<PickedEvent[]>();
  private readonly api = inject(CarouselsApi);
  private readonly trigger = viewChild.required<Button>('trigger');
  protected readonly open = signal(false);
  protected readonly query = signal('');
  protected readonly limit = signal(false);
  protected readonly existing = computed(() => new Set(this.chosen().map((item) => item.id)));
  // Preserve tick order even when a later search hides a chosen row or fails.
  protected readonly pending = signal<PickedEvent[]>([]);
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
    params: () => (this.open() ? this.query().trim() : undefined),
    loader: ({ params }) => this.api.events(params),
  });
  // A catalogue holds thousands of events. Render one page, as the Events screen does.
  protected readonly shown = linkedSignal({
    source: () => (this.results.hasValue() ? this.results.value() : []),
    computation: () => 30,
  });
  protected readonly visible = computed(() =>
    this.results.hasValue() ? this.results.value().slice(0, this.shown()) : [],
  );
  protected readonly found = computed(() =>
    this.query() && this.results.hasValue() ? eventsFound(this.results.value().length) : '',
  );

  focus() {
    this.trigger().focus();
  }
  protected start() {
    this.pending.set([]);
    this.limit.set(false);
    this.query.set('');
    this.open.set(true);
  }
  protected more() {
    this.shown.update((count) => count + 30);
  }
  protected tick(item: PickedEvent, box: HTMLInputElement) {
    this.limit.set(false);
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
