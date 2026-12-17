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
  untracked,
  viewChild,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink, Scroll } from '@angular/router';
import { first } from 'rxjs';
import { Button, Icon, Link, PageHeading } from '@oggio/components';
import { AdminApi } from './admin-api';
import { AskEvents } from './ask-events';
import { LoadState } from './load-state';
import { SavedQueries } from './saved-queries';
import { SourceAttention } from './source-attention';
import { SourceDrawer } from './source-drawer';
import { SourceTable } from './source-table';
import { SourceTrend } from './source-trend';
import {
  JobsApi,
  type Dashboard,
  type Detail,
  type Attempt,
  type Source,
  type Run,
} from './jobs-api';
import { expand, JobSearch } from './job-search';
import type { Timetable } from './source-words';
import { compileJobs, datasets, glossary, type Dataset, type Result, type Row } from './job-query';

@Service()
class JobsState {
  admin = '';
  search = new JobSearch();
  readonly selected = signal<string[]>([]);
  scroll = 0;
}
/** The filters over the list, and the statuses each lets through. */
const tabs: Record<string, string[]> = {
  Failing: ['Failed'],
  'To check': ['Degraded', 'Stale', 'Empty', 'Never run'],
  Healthy: ['Healthy'],
  Paused: ['Paused'],
  'Awaiting approval': ['Awaiting approval'],
};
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
  imports: [
    Button,
    Icon,
    Link,
    LoadState,
    PageHeading,
    RouterLink,
    AskEvents,
    SavedQueries,
    SourceAttention,
    SourceDrawer,
    SourceTable,
    SourceTrend,
  ],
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
  /** The run on this page. Empty on the list. */
  private readonly currentId = signal('');
  get id() {
    return this.currentId();
  }
  /** The source in the drawer over the list. */
  protected readonly opened = signal('');
  protected readonly failing = signal(false);
  readonly isRun = this.route.snapshot.url[0]?.path === 'runs';
  readonly data = signal<Dashboard | null>(null);
  readonly detail = signal<Detail | null>(null);
  readonly attempts = signal<Attempt[] | null>(null);
  readonly error = signal('');
  readonly busy = signal(false);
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
    () => this.discovery().find((r) => r['upcoming'] != null)?.['upcoming'] ?? undefined,
  );
  readonly success = computed(() => this.discovery().find((r) => r.status === 'Completed'));
  readonly running = computed(() => this.discovery().find(active));
  readonly problems = computed(() => this.sources().filter(needs));
  readonly failures = computed(() => this.problems().filter((s) => s.status === 'Failed').length);
  /** What is wrong, in a few words. Empty when every source that should run does. */
  readonly problem = computed(() => {
    const check = this.problems().length - this.failures() - this.tally('Awaiting approval');
    return [this.failures() && this.failures() + ' failing', check && check + ' to check']
      .filter(Boolean)
      .join(', ');
  });
  readonly byId = computed(() => new Map(this.sources().map((s) => [s.id, s])));
  readonly source = computed(() => this.byId().get(this.opened()));
  readonly run = computed(() => this.runs().find((r) => r.id === this.id));
  readonly recent = computed(
    () => this.attempts()?.filter((a) => a.source === this.opened()) ?? null,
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
  readonly rows = computed<Row[]>(() =>
    this.search.dataset() === 'Runs'
      ? this.runs()
      : this.search.dataset() === 'SourceRuns'
        ? (this.attempts() ?? [])
        : this.sources().filter((s) => tabs[this.search.tab()]?.includes(s.status) ?? true),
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
  protected readonly validate = (query: string) => compileJobs(expand(query));
  protected readonly datasets: { id: Dataset; label: string }[] = [
    { id: 'Sources', label: 'Sources' },
    { id: 'Runs', label: 'Runs' },
    { id: 'SourceRuns', label: 'Source attempts' },
  ];
  protected readonly heading = computed(
    () =>
      ({ Sources: 'All sources', Runs: 'Runs', SourceRuns: 'Source attempts' })[
        this.search.dataset()
      ],
  );
  protected readonly filters = computed(() => [
    { label: 'All', count: this.sources().length },
    ...Object.entries(tabs).map(([label, statuses]) => ({
      label,
      count: this.sources().filter((s) => statuses.includes(s.status)).length,
    })),
  ]);
  /** The sources on this page. Null when the query lists something else. */
  protected readonly listed = computed(() =>
    this.search.dataset() === 'Sources' && !this.search.plan().aggregated
      ? this.visible().map((r) => r.row as Source)
      : null,
  );
  /** Whether a filter, a query or a later page leaves the film feed out. */
  protected readonly narrowed = computed(
    () => this.search.tab() !== 'All' || !!this.search.plan().terms.length || !!this.search.page(),
  );
  /** Whether the whole page is selected and other pages hold more. */
  protected readonly more = computed(() => {
    const chosen = new Set(this.selected());
    return (
      !!this.listed()?.length &&
      this.listed()!.every((s) => chosen.has(s.id)) &&
      this.results().some((r) => !chosen.has(String(r.row['id'])))
    );
  });
  protected readonly failed = computed(() =>
    this.selected().filter((id) => this.byId().get(id)?.status === 'Failed'),
  );
  protected readonly times = computed<Timetable>(() => ({
    now: this.data()!.now,
    next: this.schedules()[0].next,
    daily: this.data()?.schedule?.split(' ')[1].split(',').length ?? 0,
  }));
  protected readonly moment = (value: unknown) => this.time(value);
  protected readonly question = computed(() => {
    const all = this.pending();
    return `Run ${all.length === 1 ? all[0].name : `${all.length} sources`} now?`;
  });
  readonly completions = computed(() => {
    const draft = expand(this.search.draft());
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
      if (!this.isRun) this.state.scroll = window.scrollY;
    });
    effect(() => {
      if (
        (this.search.dataset() === 'SourceRuns' || this.opened()) &&
        !this.attempts() &&
        !untracked(this.failing) &&
        this.data()
      )
        void this.loadAttempts();
    });
    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.opened.set(params.get('source') ?? '');
      // Behind the drawer the list stays as it is, so only another run has more to load.
      if (!this.isRun && this.data()) return this.hold();
      this.currentId.set(params.get('id') ?? '');
      this.existing = this.route.snapshot.queryParamMap.has('existing');
      this.detail.set(null);
      this.data.set(null);
      void this.refresh();
    });
  }
  /** The router goes to the top of every new address. Undo that before it shows. */
  private hold() {
    const y = window.scrollY;
    this.router.events
      .pipe(
        first((e) => e instanceof Scroll),
        takeUntilDestroyed(this.destroy),
      )
      .subscribe(() => queueMicrotask(() => window.scrollTo(0, y)));
  }
  protected close() {
    void this.router.navigateByUrl('/jobs');
  }
  /** Lists every read of the source in the drawer. */
  protected async every() {
    this.search.apply(`SourceRuns | where source = ${JSON.stringify(this.opened())}`);
    await this.router.navigateByUrl('/jobs');
    this.editor()?.nativeElement.scrollIntoView();
  }
  protected async loadAttempts() {
    this.failing.set(false);
    try {
      this.attempts.set(await this.api.attempts());
    } catch {
      this.failing.set(true);
      if (!this.opened()) this.error.set('Could not load source attempts.');
    }
  }
  visibility() {
    clearTimeout(this.timeout);
    if (!document.hidden) void this.refresh();
  }
  async refresh() {
    const requested = this.id;
    clearTimeout(this.timeout);
    if (!this.attempts()) this.failing.set(false);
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
  again() {
    this.error.set('');
    void this.refresh();
  }
  tally(status: string) {
    return this.sources().filter((s) => s.status === status).length;
  }
  seeAll() {
    this.search.tab.set('All');
    this.search.apply('Sources | where NOT status IN ("Healthy", "Paused")');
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
  toggle(id: string) {
    this.selected.update((s) => (s.includes(id) ? s.filter((v) => v !== id) : [...s, id]));
  }
  select(rows: Result[]) {
    this.selected.update((s) => [...new Set([...s, ...rows.map((r) => String(r.row['id']))])]);
  }
  selectPage(on: boolean) {
    const page = this.listed()!.map((s) => s.id);
    if (on) this.selected.update((s) => [...new Set([...s, ...page])]);
    else this.selected.update((s) => s.filter((id) => !page.includes(id)));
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
