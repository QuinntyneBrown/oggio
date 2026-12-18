import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { Alert, Announcement, Button, FormField, Icon, Textarea } from '@oggio/components';
import type { CollectionEvent, CollectionRow, RuleMatch } from './collections-api';
import { EventFinder } from './event-finder';

const most = 100;
const shownFirst = 20;

/** The Events tab: the events of a collection, by a rule or picked by hand and kept in order (L2-328). */
@Component({
  selector: 'og-collection-events-tab',
  imports: [Alert, Announcement, Button, EventFinder, FormField, Icon, RouterLink, Textarea],
  styleUrl: './collection-events-tab.scss',
  template: `
    <fieldset role="radiogroup" aria-labelledby="how">
      <legend id="how">How events are chosen</legend>
      <label
        ><input
          type="radio"
          name="how"
          [checked]="mode() === 'rule'"
          (change)="modeChange.emit('rule')"
        /><span>By a rule<small>New events that match join by themselves</small></span></label
      >
      <label
        ><input
          type="radio"
          name="how"
          [checked]="mode() === 'picked'"
          (change)="modeChange.emit('picked')"
        /><span>Hand-picked<small>Exactly these, in this order</small></span></label
      >
    </fieldset>
    @if (mode() === 'rule') {
      <og-form-field
        class="rule"
        data-field="rule"
        label="Rule"
        help="Same language as the event picker. A collection can use activity, category, tag, date, startTime, price, age, minAge, maxAge, score, verified, city, venue, organiser, title and text."
        [error]="ruleProblem()"
      >
        <og-textarea [(value)]="rule" [rows]="3" [maxLength]="2000" [spellcheck]="false" />
      </og-form-field>
    } @else {
      <div class="add">
        <og-event-finder
          label="Add an event"
          placeholder="Add an event"
          verb="Add"
          [except]="ids()"
          (typed)="full.set(false)"
          (picked)="add($event)"
        />
        @if (full()) {
          <og-alert tone="danger">A collection can hold 100 hand-picked events.</og-alert>
        }
      </div>
    }
    @if (problem()) {
      <og-alert tone="danger" [focusOnOpen]="true">{{ problem() }}</og-alert>
    }
    @if (failed()) {
      <og-alert tone="danger"
        >Couldn’t find its events. Try again.
        <og-button actions variant="link" (activated)="retry.emit()">Try again</og-button></og-alert
      >
    }
    <div>
      @if (mode() === 'rule') {
        <p class="note" role="status">
          @if (ruleProblem()) {
            Fix the rule to see its events.
          } @else if (!rule().trim()) {
            Enter a rule to see its events.
          } @else if (match().count) {
            <strong>{{ match().count }} {{ match().count === 1 ? 'event' : 'events' }}</strong>
            {{ match().count === 1 ? 'matches' : 'match' }} today · the list changes as listings do
          } @else {
            No events match today.
          }
        </p>
        @if (match().noPicture && !ruleProblem()) {
          <p class="left-out">
            <og-icon name="image-off" />
            <a routerLink="/events" [queryParams]="{ show: 'needs-images' }"
              >{{ match().noPicture }} more {{ match().noPicture === 1 ? 'matches' : 'match' }} but
              {{ match().noPicture === 1 ? 'has' : 'have' }} no picture, so
              {{ match().noPicture === 1 ? 'it’s' : 'they’re' }} left out.</a
            >
          </p>
        }
      } @else if (events().length) {
        <p class="note">
          <strong>{{ events().length }} {{ events().length === 1 ? 'event' : 'events' }}</strong> in
          this order
        </p>
      } @else {
        <p class="none">No events yet. Add some above.</p>
      }
      @if (shown().length) {
        <ol aria-label="Events in this collection" [attr.aria-busy]="finding() || null">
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
              @if (mode() === 'picked') {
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
              }
            </li>
          }
        </ol>
        @if (total() > shown().length) {
          <p class="note more">
            and {{ total() - shown().length }} more
            @if (mode() === 'picked') {
              <og-button variant="link" (activated)="all.set(true)"
                >Show all {{ total() }}</og-button
              >
            }
          </p>
        }
      }
    </div>
    <og-announcement [message]="said()" />
  `,
})
export class CollectionEventsTab {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);
  readonly events = model.required<readonly CollectionEvent[]>();
  readonly problem = input('');
  readonly mode = input.required<CollectionRow['mode']>();
  readonly modeChange = output<CollectionRow['mode']>();
  readonly rule = model.required<string>();
  readonly ruleProblem = input('');
  /** What the rule last found. */
  readonly match = input.required<RuleMatch>();
  readonly finding = input(false);
  readonly failed = input(false);
  readonly retry = output<void>();
  protected readonly full = signal(false);
  protected readonly all = signal(false);
  protected readonly said = signal('');
  protected readonly ids = computed(() => this.events().map((event) => event.id));
  protected readonly shown = computed(() => {
    if (this.mode() === 'rule')
      return this.ruleProblem() ? [] : this.match().events.slice(0, shownFirst);
    return this.all() ? this.events() : this.events().slice(0, shownFirst);
  });
  protected readonly total = computed(() =>
    this.mode() === 'rule' ? this.match().count : this.events().length,
  );

  protected add(event: CollectionEvent) {
    if (this.events().length >= most) return this.full.set(true);
    this.events.update((events) => [...events, event]);
    this.said.set(`${event.title} added, ${this.events().length} of ${this.events().length}`);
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
    this.focus(next ? `[data-key="${CSS.escape(next.id)} remove"]` : '.add input');
  }
  private focus(selector: string) {
    afterNextRender(() => this.host.querySelector<HTMLElement>(selector)?.focus(), {
      injector: this.injector,
    });
  }
}
