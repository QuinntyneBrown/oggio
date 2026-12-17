import { Component, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';

interface Details {
  title?: string;
  version: string;
  fields: Record<string, string>;
}

@Component({
  host: { '(window:beforeunload)': 'warn($event)' },
  imports: [FormsModule, RouterLink],
  template: ` <section>
    <a routerLink="/events">← Events</a>
    <h1>Event details</h1>
    @if (data()?.title) {
      <strong>{{ data()?.title }}</strong>
    }
    <p style="overflow-wrap:anywhere">
      Event ID <code>{{ eventId }}</code>
    </p>
    <p>Leave a field blank to remove it from the public page.</p>
    @if (data(); as form) {
      <form (ngSubmit)="save(form)" (input)="dirty = true" (change)="dirty = true">
        <fieldset [disabled]="saving()">
          <label
            >Status
            <select name="status" [(ngModel)]="form.fields['status']">
              <option value="">No banner</option>
              <option value="sold-out">Sold out</option>
              <option value="cancelled">Cancelled</option>
            </select>
          </label>
          @for (row of rows; track row[0]) {
            <label
              >{{ row[1] }}
              <textarea
                [name]="row[0]"
                [rows]="row[0] === 'about' ? 7 : 2"
                [maxlength]="row[2]"
                [(ngModel)]="form.fields[row[0]]"
              ></textarea>
              <small>{{ form.fields[row[0]]?.length || 0 }} / {{ row[2] }}</small>
            </label>
          }
          <button type="submit">Save details</button>
        </fieldset>
      </form>
    }
    <p role="status">{{ message() }}</p>
  </section>`,
  styles: `
    section {
      max-width: 44rem;
      margin: auto;
      padding: 2rem 1rem;
    }
    fieldset {
      min-width: 0;
      border: none;
      padding: 0;
    }
    label {
      display: grid;
      margin: 1rem 0;
      gap: 0.4rem;
    }
    textarea,
    select,
    button {
      min-width: 0;
      font: inherit;
      padding: 0.75rem;
      border: 1px solid var(--color-border-default);
      border-radius: 12px;
      background: var(--color-bg-surface);
      color: inherit;
    }
    small {
      text-align: right;
    }
    button {
      background: var(--color-accent);
      color: var(--color-fg-on-accent);
      cursor: pointer;
    }
  `,
})
export class EventDetails {
  private readonly http = inject(HttpClient);
  readonly eventId = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
  private readonly url = '/api/admin/events/' + encodeURIComponent(this.eventId) + '/details';
  readonly rows: [string, string, number][] = [
    ['summary', 'Summary', 400],
    ['about', 'About', 5000],
    ['goodToKnow', 'Good to know', 1000],
    ['car', 'By car', 1000],
    ['bus', 'By bus', 1000],
    ['bike', 'By bike', 1000],
    ['ages', 'Ages', 160],
    ['priceNote', 'Price note', 160],
    ['organiser', 'Organiser', 160],
  ];
  readonly data = signal<Details | null>(null);
  readonly message = signal('Loading…');
  readonly saving = signal(false);
  dirty = false;
  constructor() {
    this.http.get<Details>(this.url).subscribe({
      next: (form) => {
        form.fields['status'] ??= '';
        this.data.set(form);
        this.message.set('');
      },
      error: () => this.message.set('Could not load details. Reload to try again.'),
    });
  }
  warn(event: BeforeUnloadEvent) {
    if (this.dirty) event.preventDefault();
  }
  leave() {
    return !this.dirty || confirm('Discard unsaved changes?');
  }
  save(form: Details) {
    this.saving.set(true);
    this.message.set('Saving…');
    this.http.put<Details>(this.url, form, { headers: { 'X-Oggio-Admin': '1' } }).subscribe({
      next: (value) => {
        value.fields['status'] ??= '';
        this.data.set(value);
        this.dirty = false;
        this.saving.set(false);
        this.message.set('Details saved.');
      },
      error: (error: HttpErrorResponse) => {
        this.saving.set(false);
        this.message.set(
          error.status === 409
            ? 'Someone changed this event. Reload before saving.'
            : 'Save failed. Check your details and try again.',
        );
      },
    });
  }
}
