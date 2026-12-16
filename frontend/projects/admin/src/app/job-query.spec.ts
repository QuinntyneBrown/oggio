// Acceptance Test
// Traces to: L2-114, L2-058
// Description: Read-only Sources queries filter calendar health and run history while preserving the rows behind each summary.
import { describe, it, expect } from 'vitest';
import { compileJobs, examples } from './job-query';

describe('read-only calendar queries', () => {
  it('filters summaries without changing drill-down membership', () => {
    const query = compileJobs(
      'SourceRuns | summarize attempts = count() by source | where attempts >= 2',
    );
    const rows = query.run([{ source: 'one' }, { source: 'two' }, { source: 'one' }]);
    expect(rows.length).toBe(1);
    expect(rows[0].members?.length).toBe(2);
  });
  it('matches examples, precedence and contributing rows', () => {
    const now = Date.parse('2026-06-13T10:00:00Z');
    const row = {
      host: 'City Library',
      source: 'a',
      job: 'Discovery',
      status: 'Partial',
      startedAt: '2026-06-12T19:10:00Z',
      region: 'Greater Toronto',
      lastSuccess: null,
      checked: 4,
      added: 2,
    };
    for (const query of examples) expect(compileJobs(query, now).run([row])).toHaveLength(1);
    const [group] = compileJobs(examples[2], now).run([row, row, { ...row, host: 'town' }]);
    expect(group.row).toMatchObject({
      added: 4,
      attempts: 2,
      checked: 8,
      startedAt: '2026-06-12T00:00:00.000Z',
    });
    expect(group.members?.length).toBe(2);
    expect(
      compileJobs(
        'Runs | where NOT status = "Failed" AND startedAt >= 2026-06-11 OR job = "Other"',
      ).run([row]),
    ).toHaveLength(1);
  });
  it.each([
    'Sources | delete',
    'Runs | where job ~ 4',
    'Runs | where startedAt >= ago(91d)',
    'Sources | where bad = 1',
    'Sources | summarize x = sum(name)',
    'Runs | where status = "x" OR true',
    'Runs | order by constructor',
  ])('rejects %s', (q) => expect(() => compileJobs(q)).toThrow(/column/));
});
