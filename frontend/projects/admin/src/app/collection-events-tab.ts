import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  model,
  resource,
  signal,
} from '@angular/core';
import { Alert, Announcement, Button, Icon, TextField } from '@oggio/components';
import { CollectionsApi, type CollectionEvent } from './collections-api';

const most = 100;
const shownFirst = 20;

/** The Events tab: the events of a collection, picked by hand and kept in order (L2-328). */
@Component({
  selector: 'og-collection-events-tab',
  imports: [Alert, Announcement, Button, Icon, TextField],
  styleUrl: './collection-events-tab.scss',
  template: `
    <div class="add">
      <og-text-field
        type="search"
        icon="search"
        label="Add an event"
        placeholder="Add an event"
        autocomplete="off"
        [maxLength]="100"
        [value]="words()"
        (valueChange)="search($event)"
      />
      @if (full()) {
        <og-alert tone="danger">A collection can hold 100 hand-picked events.</og-alert>
      } @else if (found.error()) {
        <og-alert tone="danger"
          >Couldn’t search. Try again.
          <og-button actions variant="link" (activated)="found.reload()"
            >Try again</og-button
          ></og-alert
        >
      } @else if (offers().length) {
        <ul class="offers" aria-label="Events to add">
          @for (event of offers(); track event.id) {
            <li>
              <button type="button" (click)="add(event)">
                <img [src]="event.photo" alt="" />
                <span class="words">
                  <strong><span class="sr-only">Add </span>{{ event.title }}</strong>
                  <small>{{ event.day }} · {{ event.venue }}</small>
                </span>
                <og-icon name="plus" />
              </button>
            </li>
          }
        </ul>
      } @else if (asked() && found.hasValue()) {
        <p class="note" role="status">No events match “{{ asked() }}”.</p>
      }
    </div>
    @if (problem()) {
      <og-alert tone="danger" [focusOnOpen]="true">{{ problem() }}</og-alert>
    }
    @if (events().length) {
      <div>
        <p class="note">
          <strong>{{ events().length }} {{ events().length === 1 ? 'event' : 'events' }}</strong> in
          this order
        </p>
        <ol aria-label="Events in this collection">
          @for (event of shown(); track event.id; let index = $index) {
            <li>
              <img [src]="event.photo" alt="" loading="lazy" />
              <span class="words">
                <strong>{{ event.title }}</strong>
                <small
                  >{{ event.day }} · {{ event.venue
                  }}{{ event.activity ? ' · ' + event.activity : '' }}</small
                >
              </span>
              <span class="tools">
                <button
                  type="button"
                  [attr.data-key]="event.id + ' up'"
                  [attr.aria-label]="'Move up: ' + event.title"
                  [disabled]="index === 0"
                  (click)="move(index, -1)"
                >
                  <og-icon name="arrow-up" />
                </button>
                <button
                  type="button"
                  [attr.data-key]="event.id + ' down'"
                  [attr.aria-label]="'Move down: ' + event.title"
                  [disabled]="index === events().length - 1"
                  (click)="move(index, 1)"
                >
                  <og-icon name="arrow-down" />
                </button>
                <button
                  type="button"
                  class="remove"
                  [attr.data-key]="event.id + ' remove'"
                  [attr.aria-label]="'Remove ' + event.title"
                  (click)="remove(index)"
                >
                  <og-icon name="x" />
                </button>
              </span>
            </li>
          }
        </ol>
        @if (events().length > shown().length) {
          <p class="note more">
            and {{ events().length - shown().length }} more
            <og-button variant="link" (activated)="all.set(true)"
              >Show all {{ events().length }}</og-button
            >
          </p>
        }
      </div>
    } @else {
      <p class="none">No events yet. Add some above.</p>
    }
    <og-announcement [message]="said()" />
  `,
})
export class CollectionEventsTab {
  private readonly api = inject(CollectionsApi);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);
  readonly events = model.required<readonly CollectionEvent[]>();
  readonly problem = input('');
  protected readonly words = signal('');
  /** What the search last asked for, once the typing has paused. */
  protected readonly asked = signal('');
  protected readonly full = signal(false);
  protected readonly all = signal(false);
  protected readonly said = signal('');
  protected readonly found = resource({
    params: () => this.asked() || undefined,
    loader: ({ params }) =>
      this.api.findEvents(
        params,
        this.events().map((event) => event.id),
      ),
  });
  /** The last answer stays while the next one travels, so the list does not blink. */
  private readonly answer = linkedSignal<
    { asked: string; found?: CollectionEvent[] },
    CollectionEvent[]
  >({
    source: () => ({
      asked: this.asked(),
      found: this.found.hasValue() ? this.found.value() : undefined,
    }),
    computation: ({ asked, found }, before) => (asked ? (found ?? before?.value ?? []) : []),
  });
  protected readonly offers = computed(() =>
    this.answer().filter((offer) => !this.events().some((event) => event.id === offer.id)),
  );
  protected readonly shown = computed(() =>
    this.all() ? this.events() : this.events().slice(0, shownFirst),
  );

  constructor() {
    effect((cleanup) => {
      const words = this.words().trim();
      if (!words) return this.asked.set('');
      const timer = setTimeout(() => this.asked.set(words), 250);
      cleanup(() => clearTimeout(timer));
    });
  }

  protected search(words: string) {
    this.full.set(false);
    this.words.set(words);
  }
  protected add(event: CollectionEvent) {
    if (this.events().length >= most) return this.full.set(true);
    this.events.update((events) => [...events, event]);
    this.words.set('');
    this.said.set(`${event.title} added, ${this.events().length} of ${this.events().length}`);
    this.focus('input');
  }
  protected move(from: number, by: -1 | 1) {
    const next = [...this.events()];
    const [event] = next.splice(from, 1);
    const to = from + by;
    next.splice(to, 0, event);
    this.events.set(next);
    this.said.set(`${event.title} is now ${to + 1} of ${next.length}`);
    // The button is off at either end, so the one beside it takes focus there.
    const up = to === next.length - 1 || (by < 0 && to > 0);
    this.focus(`[data-key="${CSS.escape(event.id)} ${up ? 'up' : 'down'}"]`);
  }
  protected remove(index: number) {
    const gone = this.events()[index];
    this.full.set(false);
    this.events.update((events) => events.filter((event) => event !== gone));
    this.said.set(`${gone.title} removed`);
    const next = this.shown()[index] ?? this.shown().at(-1);
    this.focus(next ? `[data-key="${CSS.escape(next.id)} remove"]` : 'input');
  }
  private focus(selector: string) {
    afterNextRender(() => this.host.querySelector<HTMLElement>(selector)?.focus(), {
      injector: this.injector,
    });
  }
}
