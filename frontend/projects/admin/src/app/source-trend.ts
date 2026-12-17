import { Component, computed, input, signal } from '@angular/core';
import type { Read, Run } from './jobs-api';
import { kindOf, kinds, type Kind } from './source-kinds';

const day = 86400000;
const measures = { read: 'Events read', failed: 'Failed reads', time: 'Run time' };
type Measure = keyof typeof measures;
interface Day {
  label: string;
  /** Null when nothing was measured that day. */
  value: number | null;
  parts: { kind: Kind; count: number }[];
}

const mean = (values: number[]) => values.reduce((a, b) => a + b, 0) / values.length;
const seconds = (run: Run) =>
  run.startedAt && run.endedAt
    ? (Date.parse(run.endedAt) - Date.parse(run.startedAt)) / 1000
    : null;

/** What discovery read on each of the last days, how often it failed and how long it took (L2-353). */
@Component({
  selector: 'og-source-trend',
  templateUrl: './source-trend.html',
  styleUrl: './source-trend.scss',
})
export class SourceTrend {
  readonly runs = input.required<Run[]>();
  readonly read = input.required<Read[]>();
  readonly now = input.required<string>();
  protected readonly measures = Object.entries(measures) as [Measure, string][];
  protected readonly measure = signal<Measure>('read');
  protected readonly ranges = [7, 14] as const;
  protected readonly range = signal<7 | 14>(14);
  protected readonly split = signal(true);
  protected readonly stacked = computed(() => this.split() && this.measure() === 'read');

  /** Twice the range, oldest first. The first half is what the change is measured against. */
  private readonly all = computed<Day[]>(() => {
    const measure = this.measure();
    const today = Date.parse(this.now().slice(0, 10));
    return Array.from({ length: 2 * this.range() }, (_, i) => {
      const date = new Date(today - (2 * this.range() - 1 - i) * day);
      const key = date.toISOString().slice(0, 10);
      const values = this.runs()
        .filter((run) => run.queuedAt.startsWith(key))
        .map((run) => (measure === 'time' ? seconds(run) : this.count(run, measure)))
        .filter((value) => value !== null);
      const total = measure === 'time' ? mean(values) : values.reduce((a, b) => a + b, 0);
      return {
        label: date.toLocaleDateString('en-CA', {
          month: 'short',
          day: 'numeric',
          timeZone: 'UTC',
        }),
        value: values.length ? total : null,
        parts: this.parts(key),
      };
    });
  });
  protected readonly days = computed(() => this.all().slice(this.range()));
  private readonly most = computed(
    () => Math.max(1, ...this.days().map((d) => d.value ?? 0)) * 1.1,
  );

  protected readonly headline = computed(() => {
    const known = this.known(this.days());
    const total = known.reduce((a, b) => a + b, 0);
    if (!known.length) return 'Nothing measured yet';
    if (this.measure() === 'time') return this.show(mean(known)) + ' average run';
    const [one, many] =
      this.measure() === 'read' ? ['event', 'events'] : ['failed read', 'failed reads'];
    return `${total.toLocaleString('en-CA')} ${total === 1 ? one : many}${this.measure() === 'read' ? ' read' : ''}`;
  });
  /** The change per day against the same number of days before, in percent. */
  protected readonly change = computed(() => {
    const before = this.known(this.all().slice(0, this.range()));
    const after = this.known(this.days());
    if (!before.length || !after.length || !mean(before)) return null;
    return Math.round((mean(after) / mean(before) - 1) * 100);
  });
  protected readonly worse = computed(() => this.measure() !== 'read' && (this.change() ?? 0) > 0);
  protected readonly size = Math.abs;
  /** The kinds that supplied something, always in the same order and colour. */
  protected readonly legend = computed(() =>
    kinds.filter((kind) => this.days().some((d) => d.parts.some((part) => part.kind === kind))),
  );

  private count(run: Run, measure: Measure) {
    return measure === 'read' ? run.checked : run.endedAt ? (run.failed ?? null) : null;
  }
  private known(days: Day[]) {
    return days.map((d) => d.value).filter((value) => value !== null);
  }
  private parts(key: string) {
    const rows = this.read().filter((row) => row.day === key);
    return kinds
      .map((kind) => ({
        kind,
        count: rows.reduce((n, row) => n + (kindOf(row.format) === kind ? row.count : 0), 0),
      }))
      .filter((part) => part.count > 0);
  }
  protected height(value: number) {
    return (100 * value) / this.most();
  }
  protected index(kind: Kind) {
    return kinds.indexOf(kind);
  }
  protected part(row: Day, kind: Kind) {
    return row.parts.find((p) => p.kind === kind)?.count ?? 0;
  }
  protected show(value: number | null) {
    if (value === null) return 'Not measured';
    if (this.measure() !== 'time') return value.toLocaleString('en-CA');
    const total = Math.round(value);
    const minutes = Math.floor(total / 60);
    return [minutes && minutes + ' min', (total % 60 || !minutes) && (total % 60) + ' s']
      .filter(Boolean)
      .join(' ');
  }
}
