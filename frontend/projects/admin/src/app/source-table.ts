import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon, type IconName } from '@oggio/components';
import type { Source } from './jobs-api';
import { kindOf, type Kind } from './source-kinds';
import { again, ago, next, schedule, tones, type Timetable } from './source-words';

/** Every source in a row: columns when there is room, and a card when there is not (L2-354). */
@Component({
  selector: 'og-source-table',
  imports: [Icon, RouterLink],
  templateUrl: './source-table.html',
  styleUrl: './source-table.scss',
})
export class SourceTable {
  readonly rows = input.required<Source[]>();
  readonly trends = input<Record<string, number[]>>({});
  readonly owner = input(false);
  readonly selected = input<string[]>([]);
  readonly times = input.required<Timetable>();
  /** The state of the film feed, when its row leads the list. */
  readonly films = input<string | null>(null);
  readonly toggled = output<string>();
  readonly pageSelected = output<boolean>();
  readonly ran = output<string>();

  protected readonly icons: Record<Kind, IconName> = {
    'Web page': 'globe',
    'iCal feed': 'calendar',
    'Open data': 'layers',
    'RSS feed': 'rss',
    'Removed source': 'globe',
  };
  protected readonly tones = tones;
  protected readonly again = again;
  protected readonly allSelected = computed(
    () => !!this.rows().length && this.rows().every((s) => this.selected().includes(s.id)),
  );
  protected kind(s: Source) {
    return kindOf(String(s['format']));
  }
  protected schedule(s: Source) {
    return schedule(s, this.times());
  }
  protected next(s: Source) {
    const when = next(s, this.times());
    return when && 'Next ' + when;
  }
  protected ago(date: unknown) {
    return ago(date, this.times().now);
  }
  protected result(s: Source) {
    if (s['result'] === 'Failed') return `Failed after ${s['seconds']} s`;
    if (s['added'] == null) return '';
    const rejected = s['rejected'] ? ` · ${s['rejected']} rejected` : '';
    return `+${s['added']} · ${s['updated'] ?? 0} updated${rejected}`;
  }
  protected level(s: Source) {
    const health = s['health'];
    return health == null ? '' : +health < 80 ? 'bad' : +health < 95 ? 'fair' : '';
  }
  /** The last reads as a line. Equal ones lie in the middle. */
  protected line(id: string) {
    const counts = this.trends()[id] ?? [];
    if (counts.length < 2) return '';
    const low = Math.min(...counts);
    const range = Math.max(...counts) - low;
    return counts
      .map((n, i) => {
        const y = range ? 18 - ((n - low) / range) * 16 : 10;
        return `${((i / (counts.length - 1)) * 54 + 1).toFixed(1)},${y.toFixed(1)}`;
      })
      .join(' ');
  }
}
