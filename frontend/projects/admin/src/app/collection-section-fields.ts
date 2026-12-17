import { Component, computed, input, model } from '@angular/core';
import { FormField, Select, Textarea, TextField } from '@oggio/components';
import type { EditedSection, Problems } from './collection-words';
import { sourceName } from './collection-words';
import type { CollectionChoice, CollectionEvent, CollectionSection } from './collections-api';
import { EventFinder } from './event-finder';

/** The fields of one open section (L2-329 criteria 4, 6, 7 and 8). */
@Component({
  selector: 'og-collection-section-fields',
  imports: [EventFinder, FormField, Select, Textarea, TextField],
  styleUrl: './collection-section-fields.scss',
  template: `
    @let item = section();
    @switch (item.kind) {
      @case ('carousel') {
        <og-form-field
          data-field="title"
          label="Title"
          [counter]="item.title.length + ' / 40'"
          [error]="wrong('title')"
        >
          <og-text-field
            [value]="item.title"
            (valueChange)="set({ title: $event })"
            [maxLength]="40"
            autocomplete="off"
          />
        </og-form-field>
        <og-form-field data-field="source" label="Shows" [error]="wrong('source')">
          <og-select
            [options]="sources()"
            [value]="item.source"
            (valueChange)="set({ source: $event })"
          />
        </og-form-field>
        <og-form-field
          data-field="limit"
          label="Show up to"
          help="1–30 events"
          [error]="wrong('limit')"
        >
          <og-text-field
            width="age"
            inputMode="numeric"
            [value]="item.limit ? '' + item.limit : ''"
            (valueChange)="set({ limit: +$event })"
            [clean]="digits"
            autocomplete="off"
          />
        </og-form-field>
      }
      @case ('featured') {
        <og-form-field data-field="eventId" label="Event" [error]="wrong('eventId') || ended()">
          @if (item.event; as event) {
            <p class="chosen">
              <img [src]="event.photo" alt="" />
              <span>
                <strong>{{ event.title }}</strong>
                <small>{{ event.day }} · {{ event.venue }}</small>
              </span>
            </p>
          }
          <og-event-finder
            verb="Choose"
            [placeholder]="item.event ? 'Choose another event' : 'Choose an event'"
            [except]="[item.eventId]"
            (picked)="choose($event)"
          />
        </og-form-field>
        <og-form-field
          data-field="why"
          label="Why we picked it"
          [counter]="item.why.length + ' / 280'"
          [error]="wrong('why')"
        >
          <og-textarea
            [value]="item.why"
            (valueChange)="set({ why: $event })"
            [maxLength]="280"
            [rows]="2"
          />
        </og-form-field>
      }
      @default {
        <og-form-field
          data-field="heading"
          label="Heading"
          [counter]="item.heading.length + ' / 60'"
          [error]="wrong('heading')"
        >
          <og-text-field
            [value]="item.heading"
            (valueChange)="set({ heading: $event })"
            [maxLength]="60"
            autocomplete="off"
          />
        </og-form-field>
        @if (item.kind === 'text') {
          <og-form-field
            data-field="text"
            label="Text"
            help="A blank line starts a paragraph"
            [counter]="item.text.length + ' / 1,200'"
            [error]="wrong('text')"
          >
            <og-textarea
              [value]="item.text"
              (valueChange)="set({ text: $event })"
              [maxLength]="1200"
              [rows]="3"
            />
          </og-form-field>
        } @else {
          <og-form-field
            data-field="text"
            label="Text"
            [counter]="item.text.length + ' / 200'"
            [error]="wrong('text')"
          >
            <og-text-field
              [value]="item.text"
              (valueChange)="set({ text: $event })"
              [maxLength]="200"
              autocomplete="off"
            />
          </og-form-field>
        }
      }
    }
  `,
})
export class CollectionSectionFields {
  readonly section = model.required<EditedSection>();
  readonly index = input.required<number>();
  readonly others = input.required<readonly CollectionChoice[]>();
  readonly problems = input.required<Problems>();
  protected readonly digits = (words: string) => words.replace(/\D/g, '').slice(0, 2);
  protected readonly ended = computed(() =>
    this.section().eventId && !this.section().event ? 'This event has ended. Choose another.' : '',
  );
  /** A collection unpublished since it was chosen stays in the list until another is chosen. */
  protected readonly sources = computed(() => {
    const { source } = this.section();
    const others = this.others().map(({ id, name }) => ({
      value: id,
      label: 'Collection: ' + name,
    }));
    if (source !== 'self' && !others.some(({ value }) => value === source))
      others.push({ value: source, label: 'A' + sourceName(source, []).slice(1) });
    return [{ value: 'self', label: 'This collection’s events' }, ...others];
  });
  protected wrong(field: keyof CollectionSection) {
    return this.problems()[`sections.${this.index()}.${field}`] ?? '';
  }
  protected set(change: Partial<EditedSection>) {
    this.section.update((section) => ({ ...section, ...change }));
  }
  protected choose(event: CollectionEvent) {
    this.set({ eventId: event.id, event });
  }
}
