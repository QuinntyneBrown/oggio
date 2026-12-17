import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { Alert, Button, Icon, Link, PageHeading } from '@oggio/components';
import { AdminApi } from './admin-api';
import { JobsApi, type Dashboard, type Detail } from './jobs-api';
import { LoadState } from './load-state';
import { RunDetails } from './run-details';
import { RunResults } from './run-results';
import { RunSources } from './run-sources';
import { ago, length, stamp } from './source-words';

/** One run in full: whether it worked, what it changed and how each source did (L2-360). */
@Component({
  selector: 'og-run',
  imports: [
    Alert,
    Button,
    Icon,
    Link,
    LoadState,
    PageHeading,
    RouterLink,
    RunDetails,
    RunResults,
    RunSources,
  ],
  templateUrl: './run.html',
  styleUrl: './run.scss',
  host: { '(document:visibilitychange)': 'look()' },
})
export class RunPage {
  private readonly api = inject(JobsApi);
  private readonly me = inject(AdminApi).session()!.me!;
  readonly id = input.required<string>();
  /** Set when a run that was asked for joined this one. */
  readonly existing = input<string>();

  protected readonly board = signal<Dashboard | null>(null);
  protected readonly run = signal<Detail | null>(null);
  protected readonly failed = signal(false);
  protected readonly missing = signal(false);
  protected readonly utc = signal(false);
  private timeout?: ReturnType<typeof setTimeout>;
  private gone = false;

  protected readonly live = computed(() =>
    ['Queued', 'Running'].includes(this.run()?.status ?? ''),
  );
  protected readonly time = computed(() => {
    const utc = this.utc();
    return (value: unknown) => stamp(value, utc);
  });
  protected readonly names = computed(
    () => new Map((this.board()?.sources ?? []).map((s) => [s.id, s.name])),
  );
  protected readonly title = computed(() => {
    const run = this.run();
    if (!run) return 'Run';
    const what = run.job === 'Scoring' ? 'Scoring' : 'Run';
    return `${what} of ${this.time()(run.startedAt ?? run.queuedAt)}`;
  });
  protected readonly how = computed(() => {
    const { trigger, actor, scope, selected, job } = this.run()!;
    const asked = actor === this.me.id ? 'Asked for by you' : 'Asked for by an owner';
    const by = trigger === 'Manual' ? asked : trigger === 'CLI' ? 'From a terminal' : 'On schedule';
    if (job === 'Scoring') return by;
    const chosen = `${selected.length} chosen source${selected.length === 1 ? '' : 's'}`;
    return `${by} · ${scope === 'All' ? 'all sources' : chosen}`;
  });
  protected readonly total = computed(() =>
    Math.max(this.run()!.selected.length, this.run()!.results.length),
  );
  /** Whether it worked, in a few words and as a colour. */
  protected readonly outcome = computed(() => {
    const run = this.run()!;
    const [read, total] = [run.results.length, this.total()];
    const [failed, partly, good] = ['Failed', 'Partial', 'Completed'].map((s) => this.count(s));
    const say = (words: string, tone = '') => ({ words, tone });
    if (run.status === 'Queued') return say('Waiting to start');
    if (run.status === 'Running')
      return say(run.job === 'Scoring' ? 'Scoring events' : `Reading ${read} of ${total} sources`);
    if (run.scores)
      return say(
        `${run.scores.scored.toLocaleString('en-CA')} events scored`,
        run.scores.failed ? 'bad' : 'good',
      );
    if (!read) {
      const begun = run.startedAt || run.execution;
      return say(begun ? 'The run read nothing' : 'The run didn’t start', 'bad');
    }
    if (read < total) return say(`Stopped after ${read} of ${total} sources`, 'bad');
    if (read === 1) {
      if (failed) return say('The source failed', 'bad');
      if (partly) return say('The source was partly read');
      return say(good ? 'The source was read' : 'The source was skipped', 'good');
    }
    if (failed) return say(`${failed} of ${read} sources failed`, 'bad');
    if (partly) return say(`${partly} of ${read} sources partly read`);
    if (!good) return say('No source was due', 'good');
    return say(good === 1 ? '1 source read' : `All ${good} sources read`, 'good');
  });
  protected readonly about = computed(() => {
    const run = this.run()!;
    if (this.live()) {
      const since = ago(run.startedAt ?? run.queuedAt, this.board()!.now);
      return `${run.startedAt ? 'Started' : 'Asked for'} ${since}. This page follows it.`;
    }
    if (!run.results.length && !run.scores)
      return `${run.reason ?? 'It gave no reason'}. Nothing changed for families.`;
    const took = length(run.startedAt, run.endedAt);
    const mixed = run.results.some((a) => a.status !== 'Completed');
    const line = [
      mixed && this.tally('Completed', 'read'),
      this.tally('Partial', 'partly read'),
      this.tally('Skipped', 'skipped'),
      took && `It took ${took}`,
    ]
      .filter(Boolean)
      .join(' · ');
    if (run.results.length >= this.total()) return line;
    return `${run.reason ? run.reason + '. ' : ''}The events it had read are kept. ${line}`;
  });
  protected readonly figures = computed(() => {
    const { scores, upcoming } = this.run()!;
    const figures: [string, number | null | undefined][] = scores
      ? [
          ['New scores', scores.new],
          ['Scored', scores.scored],
          ['Unchanged', scores.unchanged],
          ['Failed', scores.failed],
        ]
      : [
          ['New events', this.sum('added')],
          ['Updated', this.sum('updated')],
          ['No longer listed', this.sum('removed')],
          ['Events checked', this.sum('checked')],
          ['Live after the run', upcoming],
        ];
    return figures.map(([label, value]) => ({
      label,
      value: value?.toLocaleString('en-CA') ?? '—',
    }));
  });
  /** The sources worth another read: those that failed or were partly read, and still exist. */
  protected readonly again = computed(() =>
    this.me.role !== 'Owner' || this.live()
      ? []
      : this.run()!
          .results.filter((a) => ['Failed', 'Partial'].includes(a.status))
          .map((a) => a.source)
          .filter((id) => this.names().has(id)),
  );

  constructor() {
    effect(() => {
      this.id();
      untracked(() => {
        this.run.set(null);
        this.missing.set(false);
        void this.load();
      });
    });
    inject(DestroyRef).onDestroy(() => {
      this.gone = true;
      clearTimeout(this.timeout);
    });
  }
  private count(status: string) {
    return this.run()!.results.filter((a) => a.status === status).length;
  }
  private tally(status: string, word: string) {
    const n = this.count(status);
    return n ? `${n} ${word}` : '';
  }
  /** Null when no source measured it. */
  private sum(key: string) {
    const values = this.run()!
      .results.map((a) => a[key])
      .filter((value) => value != null);
    return values.length ? values.reduce<number>((n, value) => n + Number(value), 0) : null;
  }
  protected look() {
    clearTimeout(this.timeout);
    if (!document.hidden && this.live()) void this.load();
  }
  protected async load() {
    const id = this.id();
    clearTimeout(this.timeout);
    if (!this.run()) this.failed.set(false);
    try {
      const [board, run] = await Promise.all([this.api.dashboard(), this.api.run(id)]);
      if (this.gone || id !== this.id()) return;
      this.board.set(board);
      this.run.set(run);
      this.failed.set(false);
    } catch (error) {
      if (this.gone || id !== this.id()) return;
      if (error instanceof HttpErrorResponse && error.status === 404) this.missing.set(true);
      else this.failed.set(true);
    }
    if (this.live() && !this.missing() && !document.hidden)
      this.timeout = setTimeout(() => this.load(), 7000);
  }
}
