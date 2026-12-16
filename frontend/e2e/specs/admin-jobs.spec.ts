// Acceptance Test
// Traces to: L2-054, L2-058, L2-114
// Description: Navigate and query Sources, follow retries through reload and keep untrusted suggestions out of calendar approval.
import { test, expect } from '../fixtures/admin-jobs';

test('first page and first query fit the calendar history budget', async ({ jobs }) => {
  test.setTimeout(90000);
  const dashboard: number[] = [],
    queries: number[] = [];
  const count = process.env['OGGIO_JOBS_BENCHMARK'] === '1' ? 20 : 1;
  for (let i = 0; i < count; i++) {
    const start = Date.now();
    await jobs.open('/jobs');
    await expect(jobs.results).toHaveCount(20);
    dashboard.push(Date.now() - start);
    await jobs.openQuery();
    const before = Date.now();
    await jobs.query('Sources | where status = "Failed"');
    await expect(jobs.results).toHaveCount(1);
    queries.push(Date.now() - before);
  }
  if (count === 20) {
    for (const samples of [dashboard, queries]) {
      const p95 = samples.sort((a, b) => a - b)[18];
      console.log('p95 in milliseconds', p95);
      expect(p95).toBeLessThan(2000);
    }
  }
});

test('retry follows the new run on the same route and survives reload', async ({ jobs, retry }) => {
  await jobs.open('/jobs/runs/original');
  await jobs.retryFailed('calendar0');
  await expect(jobs.title).toContainText('retry');
  await expect(jobs.progress).toContainText('Running');
  await jobs.reload();
  await expect(jobs.title).toContainText('retry');
  retry.done = true;
  await expect(jobs.progress).toContainText('Completed', { timeout: 14500 });
  expect(retry.starts).toBe(1);
});

test('select across pages, correct a query and review a retry by keyboard', async ({ jobs }) => {
  await jobs.open('/jobs');
  await expect(jobs.title).toHaveText('Sources');
  for (const width of [320, 768, 1280]) await jobs.fit(width);
  await jobs.checkAccessibility();
  await jobs.selectAcrossPages();
  await jobs.query('Sources | where status = "Failed"');
  await expect(jobs.results).toHaveCount(1);
  await jobs.query('Sources | where bad = 123');
  await expect(jobs.problem).toContainText('column');
  await expect(jobs.results).toHaveCount(1);
  await jobs.reviewSelected();
  await expect(jobs.review).toContainText('calendar20');
  await jobs.escape();
  await jobs.saveAndReopen();
  await expect(jobs.results).toHaveCount(1);
});

test('untrusted publisher text and malformed local output stay outside activation', async ({
  jobs,
  calendar,
}) => {
  await jobs.open('/jobs/new');
  await jobs.readCalendar();
  await jobs.fit(320);
  await jobs.checkAccessibility();
  await jobs.suggest();
  await expect(jobs.invalid).toBeVisible();
  await jobs.reviewSource();
  await expect(jobs.button('Save and run this source')).toBeDisabled();
  await jobs.backToMapping();
  await expect(jobs.nameField).toHaveValue('Pool');
  expect(calendar.starts).toBe(0);
});

test.describe('owner approval', () => {
  test.use({
    suggestion: JSON.stringify({
      format: 'ical',
      zone: 'America/Vancouver',
      venueIndex: -1,
      confidence: 'low',
      missing: ['zone'],
    }),
  });
  for (const assisted of [true, false]) {
    test(
      assisted ? 'correct a proposed zone before activation' : 'approve a calendar without AI',
      async ({ jobs, calendar }) => {
        await jobs.open('/jobs/new');
        await jobs.readCalendar();
        if (assisted) {
          await jobs.suggest();
          await jobs.acceptSuggestion();
          await expect(jobs.zone).toHaveValue('America/Vancouver');
        }
        await jobs.completeMapping();
        await expect(jobs.button('Save and run this source')).toBeDisabled();
        expect(calendar.approvedZone).toBe('');
        await jobs.approveAndRun();
        await expect(jobs.matches).toHaveAttribute('href', '/events?run=poolcheck&source=pool');
        expect(calendar).toEqual({ starts: 1, approvedZone: 'America/Toronto' });
      },
    );
  }
});
