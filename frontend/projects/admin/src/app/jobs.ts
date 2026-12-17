import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  Service,
  signal,
  viewChild,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Button, Icon, Link, PageHeading } from '@oggio/components';
import { AdminApi } from './admin-api';
import { AskEvents } from './ask-events';
import { SavedSearches } from './saved-searches';
import {
  JobsApi,
  type Dashboard,
  type Detail,
  type Attempt,
  type Source,
  type Run,
} from './jobs-api';
import { JobSearch } from './job-search';
import { type Row, type Result, datasets, glossary, type Dataset } from './job-query';

@Service()
class JobsState {
  admin = '';
  search = new JobSearch();
  readonly selected = signal<string[]>([]);
  scroll = 0;
}
const day = 86400000;
const active = (r: Run) => ['Queued', 'Running'].includes(r.status);
const needs = (s: Source) =>
  ['Failed', 'Stale', 'Empty', 'Never run', 'Degraded', 'Awaiting approval'].includes(s.status);
function next(cron: string | null, now: Date) {
  if (!cron) return null;
  const [minute, hours] = cron.split(' ');
  for (const offset of [0, 1])
    for (const h of hours.split(',')) {
      const d = new Date(now);
      d.setUTCDate(d.getUTCDate() + offset);
      d.setUTCHours(+h, +minute, 0, 0);
      if (d > now) return d.toISOString();
    }
  return null;
}

@Component({
  selector: 'og-jobs',
  imports: [Button, Icon, Link, PageHeading, RouterLink, AskEvents, SavedSearches],
  templateUrl: './jobs.html',
  styleUrl: './jobs.scss',
  host: { '(document:visibilitychange)': 'visibility()' },
})
export class Jobs {
  private readonly api = inject(JobsApi);
  private readonly state = inject(JobsState);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  private readonly admin = inject(AdminApi).session()!.me!;
  readonly owner = this.admin.role === 'Owner';
  readonly search: JobSearch;
  readonly selected = this.state.selected;
  private readonly currentId = signal('');
  get id() {
    return this.currentId();
  }
  readonly isRun = this.route.snapshot.url[0]?.path === 'runs';
  readonly data = signal<Dashboard | null>(null);
  readonly detail = signal<Detail | null>(null);
  readonly attempts = signal<Attempt[] | null>(null);
  readonly error = signal('');
  readonly busy = signal(false);
  readonly days = signal(7);
  readonly utc = signal(false);
  readonly pending = signal<Source[]>([]);
  private readonly confirm = viewChild<ElementRef<HTMLDialogElement>>('confirm');
  private readonly editor = viewChild<ElementRef<HTMLTextAreaElement>>('editor');
  private timeout?: ReturnType<typeof setTimeout>;
  private request = '';
  private all = false;
  private restore = true;
  readonly sources = computed(() => this.data()?.sources ?? []);
  readonly runs = computed(() => this.data()?.runs ?? []);
  readonly discovery = computed(() => this.runs().filter((r) => r.job === 'Discovery'));
  readonly last = computed(() => this.discovery().find((r) => !active(r)));
  readonly latestInventory = computed(
    () => this.discovery().find((r) => r['upcoming'] != null)?.['upcoming'],
  );
  readonly success = computed(() => this.discovery().find((r) => r.status === 'Completed'));
  readonly running = computed(() => this.discovery().find(active));
  readonly problems = computed(() => this.sources().filter(needs));
  readonly failures = computed(() => this.problems().filter((s) => s.status === 'Failed').length);
  readonly never = computed(() => this.problems().filter((s) => s.status === 'Never run').length);
  readonly byId = computed(() => new Map(this.sources().map((s) => [s.id, s])));
  readonly source = computed(() => this.byId().get(this.id));
  readonly run = computed(() => this.runs().find((r) => r.id === this.id));
  readonly recent = computed(
    () =>
      this.attempts()
        ?.filter((a) => a.source === this.id)
        .slice(0, 12) ?? [],
  );
  readonly eligible = computed(() => this.pending().filter((s) => !s['skip']).length);
  readonly retry = computed(
    () =>
      this.detail()
        ?.results.filter((a) => ['Failed', 'Partial'].includes(a.status))
        .map((a) => a.source) ?? [],
  );
  readonly schedules = computed(() => {
    const d = this.data();
    if (!d) return [];
    return [
      { job: 'Discovery', purpose: 'Read events from approved sources', cron: d.schedule },
      ...(d.scoring ? [{ job: 'Scoring', purpose: 'Rate published events', cron: d.scoring }] : []),
    ].map((job) => ({
      ...job,
      next: next(job.cron, new Date(d.now)),
      latest: d.runs.find((r) => r.job === job.job),
    }));
  });
  readonly trend = computed(() => {
    const n = this.days(),
      end = Date.parse((this.data()?.now ?? '').slice(0, 10)) + day;
    const bins = Array.from({ length: 2 * n }, (_, i) => ({
      date: new Date(end - (2 * n - i) * day),
      count: 0,
      added: 0,
      complete: true,
      known: false,
    }));
    for (const r of this.discovery()) {
      const bin = bins[2 * n - Math.ceil((end - Date.parse(r.queuedAt)) / day)];
      if (bin && r.checked != null) {
        bin.count += r.checked;
        if (typeof r['added'] === 'number') bin.added += r['added'];
        else bin.complete = false;
        bin.known = true;
      }
    }
    const max = Math.max(1, ...bins.slice(n).map((b) => b.count));
    const sum = (from: number) => {
      const span = bins.slice(from, from + n);
      return span.some((b) => b.known) ? span.reduce((a, b) => a + b.count, 0) : null;
    };
    const current = bins.slice(n);
    return {
      total: sum(n),
      prior: sum(0),
      added:
        sum(n) != null && current.every((b) => b.complete)
          ? current.reduce((a, b) => a + b.added, 0)
          : null,
      first: current[0].date.toISOString().slice(0, 10),
      bars: bins.slice(n).map((b) => ({
        label:
          b.date.toISOString().slice(0, 10) +
          ' · ' +
          (b.known
            ? b.count + ' checked · ' + (b.complete ? b.added : 'Unknown') + ' new'
            : 'Unknown'),
        added: b.count && b.complete ? (100 * b.added) / b.count : 0,
        height: b.known ? Math.max(3, (b.count / max) * 100) : 0,
      })),
    };
  });
  readonly rows = computed<Row[]>(() =>
    this.search.dataset() === 'Runs'
      ? this.runs()
      : this.search.dataset() === 'SourceRuns'
        ? (this.attempts() ?? [])
        : this.sources(),
  );
  readonly results = computed<Result[]>(
    () => this.search.group()?.map((row) => ({ row })) ?? this.search.plan().run(this.rows()),
  );
  readonly visible = computed(() =>
    this.results().slice(this.search.page() * 20, this.search.page() * 20 + 20),
  );
  readonly grouped = computed(() => this.search.plan().aggregated && !this.search.group());
  readonly values = computed(() =>
    [
      ...new Set(
        this.rows()
          .map((r) => r[this.search.field()])
          .filter((v) => v != null),
      ),
    ].slice(0, 80),
  );
  readonly statuses = computed(() => [...new Set(this.sources().map((s) => s.status))]);
  readonly completions = computed(() => {
    const draft = this.search.draft();
    const dataset = (Object.keys(datasets) as Dataset[]).find((d) =>
      draft.toLowerCase().startsWith(d.toLowerCase()),
    );
    if (!dataset) return Object.keys(datasets);
    const match = draft.match(/(\w+)\s*(?:=|!=|~|>=|<=|>|<)\s*"?[^"\s]*$/);
    if (!match) return [...glossary(dataset).keys()];
    const type = glossary(dataset).get(match[1]);
    if (type === 'date') return ['ago(7d)', 'ago(30d)'];
    const rows =
      dataset === 'Sources'
        ? this.sources()
        : dataset === 'Runs'
          ? this.runs()
          : (this.attempts() ?? []);
    return [
      ...new Set(
        rows
          .map((row) => row[match[1]])
          .filter((value) => value != null)
          .map((value) => JSON.stringify(value)),
      ),
    ].slice(0, 20);
  });
  complete(value: string) {
    const draft = this.search.draft();
    this.search.draft.set(draft.replace(/"?[\w.-]*$/, () => value + ' '));
    this.editor()?.nativeElement.focus();
  }
  constructor() {
    if (this.state.admin !== this.admin.id) {
      this.state.admin = this.admin.id;
      this.selected.set([]);
      this.state.search = new JobSearch();
      this.state.scroll = 0;
    }
    this.search = this.state.search;
    this.destroy.onDestroy(() => {
      clearTimeout(this.timeout);
      if (!this.id) this.state.scroll = window.scrollY;
    });
    effect(() => {
      if (
        (this.search.dataset() === 'SourceRuns' || (this.id && !this.isRun)) &&
        !this.attempts() &&
        this.data()
      )
        void this.loadAttempts();
    });
    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.currentId.set(params.get('id') ?? '');
      this.existing = this.route.snapshot.queryParamMap.has('existing');
      this.detail.set(null);
      this.data.set(null);
      void this.refresh();
    });
  }
  private async loadAttempts() {
    try {
      this.attempts.set(await this.api.attempts());
    } catch {
      this.error.set('Could not load source attempts.');
    }
  }
  visibility() {
    clearTimeout(this.timeout);
    if (!document.hidden) void this.refresh();
  }
  async refresh() {
    const requested = this.id;
    clearTimeout(this.timeout);
    try {
      const [data, detail] = await Promise.all([
        this.api.dashboard(),
        this.isRun ? this.api.run(this.id) : null,
      ]);
      if (this.destroy.destroyed || requested !== this.id) return;
      if (this.attempts() && this.running()) await this.loadAttempts();
      this.data.set(data);
      this.detail.set(detail);
      this.error.set('');
      if (!this.id && this.restore) {
        this.restore = false;
        requestAnimationFrame(() => window.scrollTo(0, this.state.scroll));
      }
    } catch {
      this.error.set('Could not load job history. Check your access or try again.');
    }
    if (!this.destroy.destroyed && !document.hidden && (this.runs().some(active) || this.error()))
      this.timeout = setTimeout(() => this.refresh(), 7000);
  }
  time(value: unknown) {
    if (!value) return 'Unknown';
    const d = new Date(String(value));
    return this.utc()
      ? d.toISOString().slice(0, 16).replace('T', ' ') + ' UTC'
      : d.toLocaleString('en-CA', {
          month: 'short',
          day: 'numeric',
          hour: 'numeric',
          minute: '2-digit',
          timeZoneName: 'short',
        });
  }
  asId(row: Row) {
    return String(row['id']);
  }
  duration(run: Row) {
    return run['endedAt'] && run['startedAt']
      ? Math.round(
          (Date.parse(String(run['endedAt'])) - Date.parse(String(run['startedAt']))) / 1000,
        ) + 's'
      : 'Unknown';
  }
  age(source: Source) {
    return source.lastSuccess
      ? Math.floor((Date.parse(this.data()!.now) - Date.parse(source.lastSuccess)) / 3600000) + ' h'
      : 'Unknown';
  }
  toggle(id: string) {
    this.selected.update((s) => (s.includes(id) ? s.filter((v) => v !== id) : [...s, id]));
  }
  select(rows: Result[]) {
    this.selected.update((s) => [...new Set([...s, ...rows.map((r) => String(r.row['id']))])]);
  }
  apply() {
    if (!this.search.apply()) {
      const el = this.editor()?.nativeElement,
        at = this.search.error()?.offset ?? 0;
      el?.focus();
      el?.setSelectionRange(at, at + 1);
    }
  }
  review(ids: string[] | null) {
    this.all = ids === null;
    this.request = crypto.randomUUID();
    this.pending.set(
      this.sources().filter((s) => (ids === null ? s['enabled'] : ids.includes(s.id))),
    );
    this.confirm()?.nativeElement.showModal();
  }
  async start() {
    if (this.busy() || !this.pending().length) return;
    this.busy.set(true);
    try {
      const result = await this.api.start(
        this.request,
        this.all ? null : this.pending().map((s) => s.id),
        this.pending().map((s) => s.id),
      );
      this.confirm()?.nativeElement.close();
      this.selected.set([]);
      await this.router.navigate(['/jobs/runs', result.id], {
        queryParams: result.existing ? { existing: 1 } : {},
      });
    } catch {
      this.error.set('Could not queue discovery. Check your access and source selection.');
    } finally {
      this.busy.set(false);
    }
  }
  existing = this.route.snapshot.queryParamMap.has('existing');
  summary(row: Row) {
    return Object.entries(row)
      .map(([key, value]) => key + ' · ' + (value ?? 'Unknown'))
      .join('  /  ');
  }
}
