import { Component, computed, input, signal } from '@angular/core';
import { Button, Chip, Icon, TextField } from '@oggio/components';
import { AskEvents } from './ask-events';
import type { PickedEvent } from './carousels-api';
import { EventFilters } from './event-filters';
import { eventOrders, type EventSearch } from './event-search';
import { QueryField } from './query-field';
import { SavedQueries } from './saved-queries';

@Component({
  imports: [AskEvents, Button, Chip, EventFilters, Icon, QueryField, SavedQueries, TextField],
  selector: 'og-event-search-tools',
  styleUrl: './event-search-tools.scss',
  templateUrl: './event-search-tools.html',
})
export class EventSearchTools {
  readonly search = input.required<EventSearch>();
  readonly items = input.required<PickedEvent[]>();
  readonly activities = input.required<string[]>();
  protected readonly expanded = signal(false);
  protected readonly find = signal('');
  reset() {
    this.find.set('');
    this.search().clear();
  }
  protected readonly orders = eventOrders.filter(([order]) => order !== 'driveMinutes ASC');
  protected readonly custom = computed(
    () => !this.orders.some(([order]) => order === this.search().applied().order),
  );
  protected readonly words = computed(() => this.search().words(this.items(), this.activities()));
  protected readonly instructions = computed(
    () =>
      'Translate the request into JSON with one query string. Use only these event fields: ' +
      this.search().keys.join(', ') +
      '. Use comparisons, ~ for contains, IN ("one", "two"), AND, OR, NOT, parentheses and optional ORDER BY field ASC or DESC. Quote text, ISO dates and HH:mm times. Use unquoted today. Free means price = 0.',
  );
  protected readonly examples = [
    'Free events today',
    'Evening events for older children',
    'Best-rated events in Toronto',
  ];
  protected readonly selected = computed(
    () =>
      new Set(
        this.search()
          .picked('activity')
          .map((name) => name.toLowerCase()),
      ),
  );
  // Count each event once per activity with the other filters and current tab still applied.
  protected readonly counts = computed(() => {
    const counts = new Map<string, number>();
    const items = this.search().without('activity').filter(this.items(), this.eligible);
    for (const item of items) {
      for (const key of new Set(item.facts?.activity.map((name) => name.toLowerCase())))
        counts.set(key, (counts.get(key) ?? 0) + 1);
    }
    return counts;
  });
  protected readonly choices = computed(() => {
    const needle = this.find().trim().toLowerCase();
    return this.activities()
      .filter((name) => name.toLowerCase().includes(needle))
      .map((name) => ({
        name,
        count: this.counts().get(name.toLowerCase()) ?? 0,
        on: this.selected().has(name.toLowerCase()),
      }));
  });
  // Events has no household. The query compiler rejects eligibility conditions.
  protected readonly eligible = () => false;
  protected toggle(mode: 'Ask' | 'Query') {
    const search = this.search();
    search.switch(search.mode() === mode ? 'Filters' : mode);
  }
  protected propose(text: string) {
    this.search().switch('Query');
    this.search().edit(text);
  }
}
