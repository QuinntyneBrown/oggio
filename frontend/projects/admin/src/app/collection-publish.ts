import {
  Component,
  ElementRef,
  afterRenderEffect,
  effect,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { Button, DatePicker, Dialog, FormField, TextField } from '@oggio/components';
import { dateAndTime } from './score-time';

/** Asks when families should see a collection, or its changes (L2-330 criterion 3). */
@Component({
  selector: 'og-collection-publish',
  imports: [Button, DatePicker, Dialog, FormField, TextField],
  styleUrl: './collection-publish.scss',
  template: `
    <og-dialog
      [heading]="published() ? 'Publish your changes?' : 'Publish ' + name() + '?'"
      [confirmation]="true"
      [busy]="busy()"
      [busyStatus]="later() ? 'Scheduling…' : 'Publishing…'"
      describedby="publish-lead"
      [(open)]="open"
    >
      <p id="publish-lead">
        The page goes live at <strong>oggio.ca/c/{{ slug() }}</strong> with {{ events() }}
        {{ events() === 1 ? 'event' : 'events' }}.
        @if (subscribers(); as count) {
          {{ count.toLocaleString('en-CA') }}
          {{ count === 1 ? 'subscriber gets' : 'subscribers get' }} the next update as normal.
        }
      </p>
      <fieldset [disabled]="busy()">
        <legend class="sr-only">When</legend>
        <label
          ><input
            type="radio"
            name="publish-when"
            [checked]="!later()"
            (change)="later.set(false)"
          /><span>Now</span></label
        >
        <label
          ><input
            type="radio"
            name="publish-when"
            [checked]="later()"
            (change)="later.set(true)"
          /><span>At a date and time<small>Toronto time</small></span></label
        >
        @if (later()) {
          <div class="when">
            <og-form-field label="Date" [error]="asked() && !date() ? 'Choose a date.' : ''">
              <og-date-picker [value]="date()" (valueChange)="date.set($event); changed.emit()" />
            </og-form-field>
            <og-form-field
              label="Time"
              [error]="asked() && !time() ? 'Choose a time.' : date() ? problem() : ''"
            >
              <og-text-field
                type="time"
                [value]="time()"
                (valueChange)="time.set($event); changed.emit()"
              />
            </og-form-field>
          </div>
        }
      </fieldset>
      <og-button actions variant="ghost" [disabled]="busy()" (activated)="open.set(false)"
        >Cancel</og-button
      >
      <og-button actions [loading]="busy()" (activated)="confirm()">{{
        later() ? (busy() ? 'Scheduling…' : 'Schedule') : busy() ? 'Publishing…' : 'Publish now'
      }}</og-button>
    </og-dialog>
  `,
})
export class CollectionPublish {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  readonly open = model.required<boolean>();
  readonly name = input.required<string>();
  readonly slug = input.required<string>();
  readonly events = input.required<number>();
  /** Null while its emails are off. */
  readonly subscribers = input.required<number | null>();
  readonly published = input.required<boolean>();
  /** The time already set, if any. */
  readonly goesLiveAt = input.required<string | null>();
  /** Why the server refused the time. */
  readonly problem = input.required<string>();
  readonly busy = input.required<boolean>();
  /** The date or time changed, so what was wrong with it may not be any more. */
  readonly changed = output<void>();
  /** Null for now, or a time such as "2026-06-15T07:00" in Toronto. */
  readonly confirmed = output<string | null>();
  protected readonly later = signal(false);
  protected readonly date = signal('');
  protected readonly time = signal('');
  /** Schedule was pressed, so an empty field says what it needs. */
  protected readonly asked = signal(false);

  constructor() {
    effect(() => {
      if (!this.open()) return;
      const set = this.goesLiveAt();
      const tomorrow = dateAndTime(new Date(Date.now() + 86_400_000)).date;
      const { date, time } = set ? dateAndTime(new Date(set)) : { date: tomorrow, time: '07:00' };
      this.later.set(!!set);
      this.date.set(date);
      this.time.set(time);
      this.asked.set(false);
    });
    // The server has the last word on a time. The field it refused takes focus once it can.
    afterRenderEffect(() => {
      if (this.problem() && !this.busy()) this.focus('time');
    });
  }

  protected confirm() {
    if (!this.later()) return this.confirmed.emit(null);
    this.asked.set(true);
    if (!this.date()) this.focus('date');
    else if (!this.time()) this.focus('time');
    else this.confirmed.emit(`${this.date()}T${this.time()}`);
  }
  private focus(type: 'date' | 'time') {
    this.host.querySelector<HTMLElement>(`input[type="${type}"]`)?.focus();
  }
}
