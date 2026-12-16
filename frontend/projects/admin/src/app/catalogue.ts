import { computed, inject, resource, signal } from '@angular/core';
import { AdminApi } from './admin-api';
import { eventRow, type AdminEvent } from './models';

// Each routed view gets fresh server data. Only explicit changes affect the public pick.
export class EventList {
  readonly api = inject(AdminApi);
  constructor(private readonly context: Record<string, string> = {}) {}
  readonly source = resource({ loader: () => this.api.events(this.context) });
  readonly query = signal('');
  readonly rows = computed(() => {
    const data = this.source.hasValue() ? this.source.value() : undefined;
    return (
      data?.events.map((event) => eventRow(event, data.defaultId, data.scores?.[event.id])) ?? []
    );
  });
  readonly home = computed(() => this.rows().find((row) => row.live));
  readonly matches = computed(() => {
    const q = this.query().trim().toLowerCase();
    return this.rows().filter((row) => row.keywords.includes(q));
  });
  update(event: AdminEvent) {
    this.source.update(
      (data) =>
        data && { ...data, events: data.events.map((e) => (e.id === event.id ? event : e)) },
    );
  }
}

/** The result of a search in words, announced when it changes. */
export function eventsFound(count: number) {
  return count ? `${count} ${count === 1 ? 'event' : 'events'} found` : 'No events found';
}
