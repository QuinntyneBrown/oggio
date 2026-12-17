import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon, type IconName } from '@oggio/components';
import type { Source } from './jobs-api';
import { kindOf, type Kind } from './source-kinds';

const hour = 3600000;
/** A length of time in its largest whole unit. */
function span(ms: number) {
  if (ms < hour) return Math.max(1, Math.round(ms / 60000)) + ' min';
  return ms < 48 * hour ? Math.floor(ms / hour) + ' h' : Math.floor(ms / hour / 24) + ' days';
}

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
  readonly now = input.required<string>();
  /** When the next scheduled run starts, and how many there are in a day. */
  readonly upcoming = input<string | null>(null);
  readonly daily = input(0);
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
  protected readonly tones: Record<string, string> = {
    Healthy: 'good',
    Failed: 'bad',
    Paused: 'quiet',
    'Awaiting approval': 'quiet',
    'Not connected': 'quiet',
  };
  protected readonly allSelected = computed(
    () => !!this.rows().length && this.rows().every((s) => this.selected().includes(s.id)),
  );
  protected kind(s: Source) {
    return kindOf(String(s['format']));
  }
  protected again(s: Source) {
    return ['Failed', 'Degraded'].includes(s.status);
  }
  protected schedule(s: Source) {
    if (s.status === 'Paused') return 'Paused';
    if (!s['enabled']) return 'Not yet';
    return this.daily() === 1
      ? 'Once a day'
      : this.daily()
        ? `${this.daily()} times a day`
        : 'By hand';
  }
  /** A source that is not due yet waits for a later run than the next one. */
  protected next(s: Source) {
    const start = this.upcoming();
    if (!start || !s['enabled']) return '';
    const left = Math.max(Date.parse(start), Date.parse(s.nextDue ?? start)) - this.time();
    return 'Next in ' + span(left);
  }
  protected ago(date: unknown) {
    return date ? span(this.time() - Date.parse(String(date))) + ' ago' : 'never';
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
  private time() {
    return Date.parse(this.now());
  }
}
