import { Component, computed, input, signal } from '@angular/core';
import { Button, Icon, TagFilter, tagsInUse } from '@oggio/components';
import type { PickedEvent } from './carousels-api';
import { datePresets, times, type EventSearch, type ListField, type Time } from './event-search';

/** Every filter the picker offers, from the most used down. Each one writes query criteria. */
@Component({
  selector: 'og-event-filters',
  imports: [Button, Icon, TagFilter],
  templateUrl: './event-filters.html',
  styleUrl: './event-filters.scss',
})
export class EventFilters {
  readonly search = input.required<EventSearch>();
  /** Every event the server found, before any filter. */
  readonly items = input.required<PickedEvent[]>();
  readonly home = input(false);
  readonly eligible = input.required<(event: PickedEvent) => boolean>();

  protected readonly timeNames = Object.keys(times) as Time[];
  protected readonly ages = Array.from({ length: 18 }, (_, age) => age);
  protected readonly prices = [
    { label: 'Any', value: null },
    { label: 'Free', value: 0 },
    { label: 'Up to $10', value: 10 },
    { label: 'Up to $20', value: 20 },
  ];
  protected readonly checks = computed(() =>
    this.home()
      ? [
          { label: 'Ready', value: 'true' },
          { label: 'All', value: '' },
          { label: 'Not ready', value: 'false' },
        ]
      : [
          { label: 'Eligible', value: 'true' },
          { label: 'All', value: '' },
          { label: 'Not eligible', value: 'false' },
        ],
  );
  protected readonly presets = computed(() => datePresets(this.search().today()));

  /** The far end of the slider stands for any drive. */
  protected readonly farthest = 90;
  protected readonly travel = computed(() => this.search().limit('driveMinutes', '<='));
  protected setTravel(minutes: number) {
    this.search().setLimit('driveMinutes', '<=', minutes >= this.farthest ? null : minutes);
  }
  protected readonly score = computed(() => this.search().limit('score', '>='));

  /** The tags these events carry, each with how many carry it (L2-394). */
  protected readonly tagsInUse = computed(() =>
    tagsInUse(this.items().map((item) => item.facts?.tags ?? [])),
  );

  /** Ticking lists, each with the number of events a choice would leave. */
  protected readonly lists = computed(() =>
    (
      [
        { field: 'category', label: 'Category', first: 6 },
        { field: 'city', label: 'Location', first: 5 },
      ] as const
    ).map(({ field, label, first }) => {
      const left = new Map<string, number>();
      for (const item of this.items()) {
        const value = this.read(item, field);
        if (value) left.set(value, 0);
      }
      for (const item of this.search().without(field).filter(this.items(), this.eligible())) {
        const value = this.read(item, field);
        if (value) left.set(value, left.get(value)! + 1);
      }
      const choices = [...left]
        .map(([value, count]) => ({ value, count, on: this.on(field, value) }))
        .sort((a, b) => b.count - a.count || a.value.localeCompare(b.value));
      return { field, label, first, choices };
    }),
  );
  protected readonly whole = signal<ReadonlySet<ListField>>(new Set());
  protected expand(field: ListField) {
    this.whole.update((open) => {
      const next = new Set(open);
      if (!next.delete(field)) next.add(field);
      return next;
    });
  }

  /** Too many to list, so a few show and a field finds the rest. */
  protected readonly finders = computed(() =>
    (
      [
        { field: 'venue', label: 'Venue', find: 'Find a venue' },
        { field: 'organiser', label: 'Organiser', find: 'Find an organiser' },
      ] as const
    ).map(({ field, label, find }) => {
      const words = this.words()[field].trim().toLowerCase();
      const names = new Set<string>();
      for (const item of this.items()) {
        const value = this.read(item, field);
        if (value?.toLowerCase().includes(words)) names.add(value);
      }
      const choices = [...names]
        .sort((a, b) => a.localeCompare(b))
        .map((value) => ({ value, on: this.on(field, value) }))
        .sort((a, b) => Number(b.on) - Number(a.on))
        .slice(0, 5);
      return { field, label, find, choices };
    }),
  );
  protected readonly words = signal({ venue: '', organiser: '' });
  protected look(field: 'venue' | 'organiser', words: string) {
    this.words.update((all) => ({ ...all, [field]: words }));
  }
  private read(item: PickedEvent, field: Exclude<ListField, 'activity'>) {
    return field === 'venue' ? item.venue : item.facts?.[field];
  }
  private on(field: ListField, value: string) {
    return this.search()
      .picked(field)
      .some((item) => item.toLowerCase() === value.toLowerCase());
  }

  /** What is wrong with the postal code, in words. */
  protected readonly place = signal('');
  protected near(field: HTMLInputElement) {
    const ok = this.search().near(field.value);
    this.place.set(ok ? '' : 'Enter a postal code, such as M5V 2T6.');
    if (!ok) field.focus();
  }
  protected age(value: string) {
    return value === '' ? null : Number(value);
  }
  reset() {
    this.place.set('');
    this.words.set({ venue: '', organiser: '' });
    this.search().clear();
  }
}
