import { Component, computed, input, signal } from '@angular/core';
import { Button, Chip, Icon, TextField } from '@oggio/components';
import { AskInWords } from './ask-in-words';
import type { PickedEvent } from './carousels-api';
import { EventFilters } from './event-filters';
import { eventOrders, type EventSearch } from './event-search';
import type { PlainArea, PlainContext } from './plain-query';
import { QueryField } from './query-field';
import { SavedQueries } from './saved-queries';

@Component({
  imports: [AskInWords, Button, Chip, EventFilters, Icon, QueryField, SavedQueries, TextField],
  selector: 'og-event-search-tools',
  styleUrl: './event-search-tools.scss',
  templateUrl: './event-search-tools.html',
})
export class EventSearchTools {
  readonly search = input.required<EventSearch>();
  readonly items = input.required<PickedEvent[]>();
  readonly activities = input.required<string[]>();
  /** The areas and the cities their events are in, from the server (L2-405). */
  readonly areas = input<PlainArea[]>([]);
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
  /** What Ask reads plain words against: today and the names the events use (L2-405). */
  protected readonly context = computed<PlainContext>(() => {
    const names = (read: (item: PickedEvent) => string | string[] | null | undefined) =>
      [...new Set(this.items().flatMap((item) => read(item) || []))].sort((a, b) =>
        a.localeCompare(b),
      );
    return {
      today: this.search().today(),
      areas: this.areas(),
      cities: names((item) => item.facts?.city),
      activities: this.activities(),
      categories: names((item) => item.facts?.category),
      tags: names((item) => item.facts?.tags),
    };
  });
  /** The query filled in, where Ask starts (issue 787). One that does not compile is left in Query. */
  protected readonly start = computed(() => {
    const text = this.search().draft().trim();
    try {
      if (text) this.search().validate(text);
      return text;
    } catch {
      return '';
    }
  });
  protected readonly examples = [
    'Free events tomorrow',
    'Evening events in the GTA this weekend',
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
  /** Use query runs the suggestion as Apply does (L2-405 criterion 5). */
  protected run(text: string) {
    this.search().switch('Query');
    this.search().applyFilter(text);
  }
}
