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
  output,
  resource,
  signal,
} from '@angular/core';
import { Alert, Button, Icon, TextField } from '@oggio/components';
import { CollectionsApi, type CollectionEvent } from './collections-api';

/** Finds published, upcoming events by title and offers each one once (L2-328 criterion 6, L2-329 criterion 7). */
@Component({
  selector: 'og-event-finder',
  imports: [Alert, Button, Icon, TextField],
  styleUrl: './event-finder.scss',
  template: `
    <og-text-field
      type="search"
      icon="search"
      [label]="label()"
      [placeholder]="placeholder()"
      autocomplete="off"
      [maxLength]="100"
      [value]="words()"
      (valueChange)="search($event)"
    />
    @if (found.error()) {
      <og-alert tone="danger"
        >Couldn’t search. Try again.
        <og-button actions variant="link" (activated)="found.reload()"
          >Try again</og-button
        ></og-alert
      >
    } @else if (offers().length) {
      <ul [attr.aria-label]="'Events to ' + verb().toLowerCase()">
        @for (event of offers(); track event.id) {
          <li>
            <button type="button" (click)="pick(event)">
              <img [src]="event.photo" alt="" />
              <span class="words">
                <strong
                  ><span class="sr-only">{{ verb() }} </span>{{ event.title }}</strong
                >
                <small>{{ event.day }} · {{ event.venue }}</small>
              </span>
              <og-icon name="plus" />
            </button>
          </li>
        }
      </ul>
    } @else if (asked() && found.hasValue()) {
      <p role="status">No events match “{{ asked() }}”.</p>
    }
  `,
})
export class EventFinder {
  private readonly api = inject(CollectionsApi);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);
  /** The field's name where no visible label gives it one. */
  readonly label = input('');
  readonly placeholder = input.required<string>();
  /** What choosing an event does, such as "Add". */
  readonly verb = input.required<string>();
  /** The IDs of events already chosen. They are not offered again. */
  readonly except = input<readonly string[]>([]);
  readonly typed = output<void>();
  readonly picked = output<CollectionEvent>();
  protected readonly words = signal('');
  /** What the search last asked for, once the typing has paused. */
  protected readonly asked = signal('');
  protected readonly found = resource({
    params: () => this.asked() || undefined,
    loader: ({ params }) => this.api.findEvents(params, [...this.except()]),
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
    this.answer().filter((offer) => !this.except().includes(offer.id)),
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
    this.words.set(words);
    this.typed.emit();
  }
  protected pick(event: CollectionEvent) {
    this.words.set('');
    this.picked.emit(event);
    this.focus();
  }
  /** Goes to the field, which is where the next search starts. */
  focus() {
    afterNextRender(() => this.host.querySelector('input')?.focus(), { injector: this.injector });
  }
}
