import { Component, computed, inject, resource, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon, PageHeading, Tabs } from '@oggio/components';
import { CarouselsApi, kinds, rules, signals, type CarouselRow } from './carousels-api';
import { LoadState } from './load-state';

@Component({
  imports: [Icon, LoadState, PageHeading, RouterLink, Tabs],
  selector: 'og-carousels',
  styleUrl: './carousels.scss',
  templateUrl: './carousels.html',
})
export class Carousels {
  private readonly api = inject(CarouselsApi);
  protected readonly source = resource({ loader: () => this.api.list() });
  protected readonly filter = signal(0);
  protected readonly kinds = kinds;
  protected readonly statuses = { draft: 'Draft', live: 'Live', paused: 'Paused' };
  private readonly rows = computed(() =>
    this.source.hasValue()
      ? this.source.value().rows.map((row, i) => ({
          ...row,
          position: i + 1,
          fill: filledBy(row),
        }))
      : [],
  );
  protected readonly filters = computed(() => {
    const all = this.rows();
    return [
      { label: 'All', rows: all },
      { label: 'Live', rows: all.filter((row) => row.status === 'live') },
      { label: 'Drafts', rows: all.filter((row) => row.status === 'draft') },
      { label: 'Suggested', rows: [] },
    ].map((item) => ({ ...item, count: item.rows.length }));
  });
}

function filledBy(row: CarouselRow) {
  if (row.rule) return 'Rule: ' + rules[row.rule];
  if (row.signal) return 'Signal: ' + signals[row.signal];
  return row.eventCount === 1 ? '1 event' : row.eventCount + ' events';
}
