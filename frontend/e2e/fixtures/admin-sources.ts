import { test as base, expect } from './admin';
import { SourcesPage } from '../pages/admin-sources';

const now = '2026-06-14T09:40:00Z';
const at = (daysAgo: number, time = '04:00') =>
  new Date(Date.parse(now) - daysAgo * 86400000).toISOString().slice(0, 11) + time + ':00Z';

const source = (id: string, name: string, format: string, more: object = {}) => ({
  id,
  name,
  host: id + '.example',
  region: 'Toronto',
  format,
  status: 'Healthy',
  enabled: true,
  approved: true,
  managed: true,
  failures: 0,
  upcoming: 20,
  lastAttempt: at(0),
  lastSuccess: at(0),
  nextDue: at(-1),
  result: 'Completed',
  added: 3,
  updated: 2,
  rejected: 1,
  seconds: 12,
  health: 99,
  ...more,
});

export const sources = [
  source('museum', 'Harbour Museum', 'local-program'),
  source('library', 'City Library', 'library-ical'),
  source('dome', 'The Dome', 'local-venue', {
    status: 'Failed',
    reason: 'Publisher unavailable',
    failures: 2,
    lastSuccess: at(1),
    result: 'Failed',
    seconds: 30,
    health: 72,
  }),
  source('lido', 'Salt Bay Lido', 'ical', {
    status: 'Awaiting approval',
    enabled: false,
    approved: false,
    upcoming: null,
    lastAttempt: null,
    lastSuccess: null,
    result: null,
    added: null,
    health: null,
  }),
  source('park', 'Stanmer Park', 'rss', { status: 'Degraded', reason: '3 events had no date' }),
  source('bats', 'The Very Long Name of the Brighton and Hove Bat Group', 'ical', {
    status: 'Failed',
    reason: 'Address not found',
    failures: 3,
    lastSuccess: at(3),
    result: 'Failed',
    seconds: 2,
    health: 41,
  }),
  source('fair', 'Summer Fair', 'local-schema', { status: 'Paused', enabled: false }),
  source('arts', 'Arts Data', 'artsdata', { status: 'Empty', upcoming: 0 }),
  source('farm', 'City Farm', 'local-daily', { status: 'Never run', lastSuccess: null }),
];

/** One run a day for 28 days: 100 events a day for the last 14, and 80 for the 14 before. */
const runs = Array.from({ length: 28 }, (_, day) => ({
  id: 'run' + day,
  job: 'Discovery',
  trigger: 'Schedule',
  scope: 'All',
  status: 'Completed',
  queuedAt: at(day),
  startedAt: at(day),
  endedAt: at(day, '04:01'),
  checked: day < 14 ? 100 : 80,
  added: 5,
  updated: 3,
  failed: day < 2 ? 2 : 0,
  upcoming: 753,
  total: 9,
  progress: 9,
}));

const read = Array.from({ length: 14 }, (_, day) =>
  [
    ['local-program', 40],
    ['local-venue', 10],
    ['library-ical', 30],
    ['artsdata', 15],
    ['rss', 5],
  ].map(([format, count]) => ({ day: at(day).slice(0, 10), format, count })),
).flat();

export const dashboard = {
  environment: 'Test',
  now,
  sources,
  runs,
  read,
  trends: Object.fromEntries(
    sources.filter((s) => s.lastAttempt).map((s) => [s.id, [12, 14, 13, 18, 17, 20, 20]]),
  ),
  unavailable: [],
  filmStatus: 'Healthy',
  schedule: '0 10,12,16,21 * * *',
};

export const test = base.extend<{
  board: Partial<typeof dashboard>;
  broken: { on: boolean };
  sources: SourcesPage;
}>({
  board: [{}, { option: true }],
  broken: async ({}, use) => use({ on: false }),
  sources: async ({ page, board, broken }, use) => {
    await page.route('**/api/admin/jobs', (route) =>
      broken.on
        ? route.fulfill({ status: 500 })
        : route.fulfill({ json: { ...dashboard, ...board } }),
    );
    await use(new SourcesPage(page));
  },
});
export { expect };
