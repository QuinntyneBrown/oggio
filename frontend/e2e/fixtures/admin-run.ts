import { expect, test as base } from './admin-sources';
import { RunPage } from '../pages/admin-run';

const at = (time: string) => `2026-06-14T${time}Z`;
const result = (source: string, status: string, more: object = {}) => ({
  source,
  host: source + '.example',
  status,
  reason: null,
  startedAt: at('08:02:11'),
  endedAt: at('08:02:15'),
  checked: 40,
  added: 3,
  updated: 5,
  unchanged: 32,
  removed: 1,
  rejected: 2,
  duplicates: 4,
  requests: 1,
  bytes: 20480,
  nextDue: at('12:00:00'),
  ...more,
});
const nothing = {
  checked: null,
  added: null,
  updated: null,
  unchanged: null,
  removed: null,
  rejected: null,
  duplicates: null,
};
const read = [
  result('museum', 'Completed'),
  result('farm', 'Skipped', { ...nothing, reason: 'Not due', requests: 0, bytes: 0 }),
  result('park', 'Partial', { added: 2, updated: 0, removed: null, endedAt: at('08:02:32') }),
  result('library', 'Completed', { added: 0 }),
  result('dome', 'Failed', { ...nothing, reason: 'Publisher unavailable', nextDue: null }),
  result('oldzoo', 'Failed', { ...nothing, reason: 'Blocked by publisher policy' }),
];

/** A run on schedule that read six sources: two failed, one was partly read and one was skipped. */
export const run = {
  id: 'run0',
  job: 'Discovery',
  trigger: 'Scheduled',
  scope: 'All',
  selected: read.map((r) => r.source),
  actor: null as string | null,
  queuedAt: at('08:00:04'),
  startedAt: at('08:02:11') as string | null,
  endedAt: at('08:05:38') as string | null,
  status: 'Partial',
  reason: null as string | null,
  execution: 'oggio-discovery-x7k2p' as string | null,
  platform: 'Succeeded',
  version: '2026.06.12.3',
  results: read,
  upcoming: 739 as number | null,
  uniqueChecked: 120,
  scores: undefined as object | undefined,
};
/** Runs that went another way. */
export const states = {
  completed: {
    status: 'Completed',
    selected: ['museum', 'library'],
    results: read.filter((r) => r.status === 'Completed'),
  },
  'one source': {
    status: 'Completed',
    scope: 'Selected',
    selected: ['museum'],
    results: [read[0]],
  },
  'partly read': {
    status: 'Partial',
    selected: read.slice(0, 4).map((r) => r.source),
    results: read.slice(0, 4),
  },
  stopped: {
    status: 'Timed out',
    reason: 'Worker interrupted or exceeded budget',
    results: read.slice(0, 4),
    upcoming: null,
  },
  'not started': {
    status: 'Failed',
    reason: 'Queue unavailable',
    startedAt: null,
    execution: null,
    results: [],
    upcoming: null,
  },
  queued: { status: 'Queued', startedAt: null, endedAt: null, results: [], upcoming: null },
  running: { status: 'Running', endedAt: null, results: read.slice(0, 4), upcoming: null },
  scoring: {
    job: 'Scoring',
    scope: 'Licensed feeds',
    status: 'Completed',
    selected: [],
    results: [],
    scores: { scored: 739, new: 12, unchanged: 701, failed: 0 },
  },
} satisfies Record<string, Partial<Omit<typeof run, 'results'>> & { results: object[] }>;

export const test = base.extend<{
  shown: object;
  reply: { status: number; started: object[]; next: object };
  runs: RunPage;
}>({
  shown: [{}, { option: true }],
  reply: async ({}, use) => use({ status: 200, started: [], next: {} }),
  // The Sources fixture answers for the dashboard.
  runs: async ({ page, sources, shown, reply }, use) => {
    void sources;
    await page.route('**/api/admin/jobs/runs', (route) => {
      reply.started.push(route.request().postDataJSON());
      return route.fulfill({ json: { id: 'run9', existing: false } });
    });
    await page.route('**/api/admin/jobs/runs/*', (route) =>
      route.fulfill({
        status: reply.status,
        json: route.request().url().endsWith('run9')
          ? { ...run, id: 'run9', ...states.queued }
          : { ...run, ...shown, ...reply.next },
      }),
    );
    await use(new RunPage(page));
  },
});
export { expect };
