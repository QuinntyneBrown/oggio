import { Component, computed, input, linkedSignal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon, type IconName } from '@oggio/components';
import type { Attempt } from './jobs-api';
import { length } from './source-words';

/** How a read can end, with what needs a person first. */
const results: { status: string; label: string; icon: IconName; tone: string }[] = [
  { status: 'Failed', label: 'Failed', icon: 'alert-circle', tone: 'bad' },
  { status: 'Partial', label: 'Partly read', icon: 'alert-triangle', tone: 'check' },
  { status: 'Completed', label: 'Read', icon: 'check-circle', tone: 'good' },
  { status: 'Skipped', label: 'Skipped', icon: 'ban', tone: '' },
];

/** The sources that a run read, each with its result and counts (L2-360). */
@Component({
  selector: 'og-run-results',
  imports: [Icon, RouterLink],
  templateUrl: './run-results.html',
  styleUrl: './run-results.scss',
})
export class RunResults {
  readonly results = input.required<Attempt[]>();
  readonly run = input.required<string>();
  /** The name of each source by ID. One that has gone has none. */
  readonly names = input.required<Map<string, string>>();

  protected readonly filters = computed(() => [
    { status: '', label: 'All', count: this.results().length },
    ...results
      .map(({ status, label }) => ({ status, label, count: this.of(status).length }))
      .filter((f) => f.count),
  ]);
  /** The chosen filter, kept while the run still has that result. */
  protected readonly chosen = linkedSignal<string[], string>({
    source: () => this.filters().map((f) => f.status),
    computation: (all, before) => (before && all.includes(before.value) ? before.value : ''),
  });
  protected readonly rows = computed(() =>
    results
      .filter((r) => !this.chosen() || r.status === this.chosen())
      .flatMap((result) =>
        this.of(result.status).map((a) => ({
          ...result,
          id: a.source,
          name: this.names().get(a.source) ?? String(a['host']),
          host: this.names().has(a.source) ? a['host'] : '',
          reason: a['reason'],
          counts: [
            { word: 'new', value: a['added'] },
            { word: 'updated', value: a['updated'] },
            { word: 'gone', value: a['removed'] },
          ],
          checked: a['checked'],
          took: length(a.startedAt, a['endedAt']) ?? '—',
        })),
      ),
  );
  private of(status: string) {
    return this.results().filter((a) => a.status === status);
  }
}
