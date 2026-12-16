// Acceptance Test
// Traces to: L2-106
// Description: The journey tracker's counts must match the register, count each requirement once and claim 100% only for finished work.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { percent, review } from './tracker.mjs';

const spec = (...statuses) =>
  statuses.map((status, i) => `## L2-${String(i + 1).padStart(3, '0')}: Title\n**Status:** ${status}. Evidence.\n`).join('\n---\n');
const journeys = ({ head, family, planned, journey } = {}) => `# Journeys

**1 July 2026 · ${head?.[0] ?? '2 of 4 requirements implemented (50%)'}.** It lists **${head?.[1] ?? 1} gaps** and **${head?.[2] ?? 1} partial requirements**. Each counts once.

| Area | Requirements | Implemented | Partial | Gaps | Retired |
|---|---|---:|---:|---:|---:|
| [Family](#family-journeys) | ${family?.[0] ?? '`L2-001–L2-003`'} | ${family?.[1] ?? '2/3 | 1 | 0 | 0'} |
| [New area](#new-area) | \`L2-004\` | ${planned ?? '0/1 | 0 | 1 | 0'} |

## Family journeys

**2 of 3 implemented (67%).** More to do.

| Journey | Requirements | Completion |
|---|---|---:|
| [One](a.md) | ${journey ?? 'L2-001, L2-002 | 100%'} |

## New area

**0 of 1 implemented (0%).** Later.

## Shared

| Area | Requirements | Implemented | Partial | Gaps | Completion |
|---|---|---:|---:|---:|---:|
| Part | \`L2-001–L2-002\` | 2/2 | 0 | 0 | 100% |
`;
const register = spec('Implemented', 'Implemented', 'Partial', 'Gap');

test('planned requirements count as active work without increasing gaps or completion', () => {
  const report = journeys({ head: [undefined, 0], planned: '0/1 | 0 | 0 | 0' });
  assert.deepEqual(review(report, spec('Implemented', 'Implemented', 'Partial', 'Planned')).problems, []);
});

test('a current tracker has nothing to change or report', () => {
  const result = review(journeys(), register);
  assert.deepEqual(result.problems, []);
  assert.equal(result.text, journeys());
});

test('stale counts are found and rewritten from the register', () => {
  const stale = journeys({ head: ['1 of 4 requirements implemented (25%)', 2, 1], family: [undefined, '1/3 | 2 | 0 | 0'] });
  const result = review(stale, register);
  assert.equal(result.text, journeys());
  assert.equal(result.problems.length, 2);
  assert.match(result.problems[0], /^Line 3 is out of date/);
});

test('finishing a requirement changes the area, its section and the headline', () => {
  const { text } = review(journeys(), spec('Implemented', 'Implemented', 'Implemented', 'Gap'));
  assert.match(text, /3 of 4 requirements implemented \(75%\)/);
  assert.match(text, /\| 3\/3 \| 0 \| 0 \| 0 \|/);
  assert.match(text, /\*\*3 of 3 implemented \(100%\)\.\*\*/);
});

test('a journey is as complete as the share of its requirements that are implemented', () => {
  const { text, problems } = review(journeys({ journey: 'L2-001–L2-003 | 100%' }), register);
  assert.match(text, /\| L2-001–L2-003 \| 67% \|/);
  assert.equal(problems.length, 1);
  assert.match(review(journeys({ journey: '`L2-003`, `L2-004` | 50% | 2.5' }), register).text, /\| 0% \| 2\.5 \|/);
});

test('a journey scored by criteria keeps its score, but cannot be whole with unfinished requirements', () => {
  const row = (score) => journeys({ journey: `[L2-003](spec.md#l2-003-title) | ${score}` });
  assert.deepEqual(review(row('2/3 | 67%'), register).problems, []);
  assert.match(review(row('2/3 | 90%'), register).text, /\| 2\/3 \| 67% \|/);
  assert.deepEqual(review(row('3/3 | 100%'), register).problems, ['"One" claims 100%, but L2-003 is Partial.']);
});

test('a superseded or removed requirement is retired, not a gap', () => {
  const retired = spec('Implemented', 'Superseded by L2-004', 'Removed by the design', 'Gap');
  const { text, problems } = review(journeys(), retired);
  assert.match(text, /\*\*1 gaps\*\* and \*\*0 partial requirements\*\*/);
  assert.match(text, /1 of 2 requirements implemented \(50%\)/);
  assert.match(text, /\| 1\/1 \| 0 \| 0 \| 2 \|/);
  assert.match(text, /1 of 1 implemented \(100%\)/);
  assert.match(text, /\| Part .* 1\/1 \| 0 \| 0 \| 100% \|/);
  assert.match(text, /L2-001, L2-002 \| 100%/);
  assert.ok(problems.every((problem) => problem.includes('out of date')));
});

test('all 246 active requirements can finish, but even one unfinished ID caps completion at 99%', () => {
  const report = journeys().replaceAll('L2-004', 'L2-004–L2-247');
  const complete = Array(247).fill('Implemented');
  complete[35] = 'Removed';
  const result = review(report, spec(...complete));
  assert.match(result.text, /246 of 246 requirements implemented \(100%\)/);
  assert.match(result.text, /243\/243 \| 0 \| 0 \| 1 \|/);
  assert.deepEqual(review(result.text, spec(...complete)), { text: result.text, problems: [] });
  complete[246] = 'Partial';
  assert.match(review(report, spec(...complete)).text, /245 of 246 requirements implemented \(99%\)/);
});

test('retired-only history has no active progress and cannot stand in for a journey', () => {
  const history = spec('Removed', 'Superseded', 'Removed', 'Removed');
  const result = review(journeys(), history);
  assert.match(result.text, /0 of 0 requirements implemented \(0%\)/);
  assert.match(result.text, /0\/0 \| 0 \| 0 \| 3 \|/);
  assert.ok(result.problems.some((problem) => problem.includes('no active requirements')));
});

test('each requirement belongs to exactly one area', () => {
  const twice = review(journeys({ family: ['`L2-001–L2-004`', '2/4 | 1 | 1 | 0'] }), register);
  assert.ok(twice.problems.includes('L2-004 is counted in 2 areas.'));
  const missing = review(journeys({ family: ['`L2-001–L2-002`', '2/2 | 0 | 0 | 0'] }), register);
  assert.ok(missing.problems.includes('L2-003 is counted in 0 areas.'));
  const unknown = review(journeys({ journey: 'L2-009 | 100%' }), register);
  assert.ok(unknown.problems.includes('"One" names L2-009, which is not in the register.'));
});

test('a missing headline is a problem, not a silent pass', () => {
  const { problems } = review(journeys().replace('requirements implemented (50%)', 'done'), register);
  assert.ok(problems.includes('The headline counts were not found.'));
});

test('a journey with no requirement cannot claim completion', () => {
  const { problems } = review(journeys({ journey: 'TBD | 100%' }), register);
  assert.match(problems.join('\n'), /One.*no requirement/i);
});

test('the shared breakdown accounts for each requirement in its area exactly once', () => {
  const row = '| Part | `L2-004` | 0/1 | 0 | 1 | 0% |';
  const source = journeys().replace('## Shared\n', '').replace(/^\| Part .+$/m, row);
  assert.deepEqual(review(source, register).problems, []);
  for (const [replacement, issue] of [
    ['', /L2-004.*0 rows/],
    [row + '\n' + row, /L2-004.*2 rows/],
    [row.replace('L2-004', 'L2-001'), /L2-001.*outside/],
  ]) {
    assert.match(review(source.replace(row, replacement), register).problems.join('\n'), issue);
  }
});

test('duplicate headings, repeated IDs in one cell and unknown IDs cannot inflate the report', () => {
  const problems = (text, source = register) => review(text, source).problems.join('\n');
  assert.match(problems(journeys(), register + '\n' + spec('Implemented')), /duplicate.*L2-001/i);
  assert.match(problems(journeys({ family: ['`L2-001–L2-003`, `L2-003`'] })), /repeats L2-003/);
  assert.match(problems(journeys({ journey: 'L2-001, L2-001 | 100%' })), /repeats L2-001/);
  assert.match(problems(journeys({ family: ['`L2-001–L2-005`'] })), /L2-005.*not in the register/);
  assert.match(problems(journeys().replace('Part | `L2-001–L2-002`', 'Part | `L2-009`')), /L2-009.*not in the register/);
  assert.match(problems(journeys(), register.replace('Partial', 'Pending')), /no usable status/);
});

test('Admin totals follow valid per-journey scores and the numbered criteria in L2', () => {
  const source = register.replace('Partial. Evidence.', 'Partial. Evidence.\n\n**Acceptance Criteria:**\n1. A\n2. B\n3. C');
  const admin = (score) => journeys({ journey: `L2-003 | ${score}` })
    .replace('## Family journeys', '## Family journeys\n\n**3 of 3 journey criteria met (100%).**');
  const result = review(admin('2/3 | 67%'), source);
  assert.match(result.text, /2 of 3 journey criteria met \(67%\)/);
  assert.deepEqual(review(result.text, source).problems, []);
  for (const score of ['4/3 | 99%', '0/0 | 0%', '2/2 | 100%', '3/4 | 75%']) {
    assert.match(review(admin(score), source).problems.join('\n'), /invalid criteria/i);
  }
});

test('an Admin score cannot count the same requirement twice or omit part of its declared range', () => {
  const row = '| [One](a.md) | L2-001 | 4/4 | 100% |';
  const single = journeys({ journey: 'L2-001 | 4/4 | 100%' }).replace('## Family journeys',
    '## Family journeys\n\n**4 of 4 journey criteria met (100%).** Review of L2-001 through L2-002.');
  const doubled = single.replace(row, row + '\n' + row).replace('4 of 4 journey', '8 of 8 journey');
  assert.match(review(doubled, register).problems.join('\n'), /repeats.*L2-001/i);
  assert.match(review(single, register).problems.join('\n'), /missing.*L2-002/i);
  const complete = doubled.replace(row, row.replace('L2-001', 'L2-002'));
  assert.deepEqual(review(complete, register).problems, []);
});

test('rounding never turns unfinished work into 100%', () => {
  assert.equal(percent(199, 200), 99);
  assert.equal(percent(200, 200), 100);
  assert.equal(percent(1, 3), 33);
});

test('every section in an area shows its percentage, including all old Planned variants', () => {
  for (const phrase of ['requirements implemented', 'new requirements implemented', 'new requirements fully implemented']) {
    const source = journeys().replace('0 of 1 implemented (0%)', `Planned · 0 of 1 ${phrase}`);
    const result = review(source, spec('Implemented', 'Implemented', 'Partial', 'Implemented'));
    assert.match(result.text, /\*\*1 of 1 implemented \(100%\)\.\*\* Later\./);
    assert.doesNotMatch(result.text, /Planned/);
    assert.deepEqual(review(result.text, spec('Implemented', 'Implemented', 'Partial', 'Implemented')).problems, []);
  }
  const combined = journeys().replace('(#family-journeys)', '(#family-journeys) and [Discovery](#discovery)')
    .concat('\n## Discovery\n\n**1 of 2 implemented (50%).** Combined area.\n');
  assert.match(review(combined, register).text, /2 of 3 implemented \(67%\)\.\*\* Combined area/);
  assert.match(review(combined.replace('**1 of 2 implemented (50%).**', ''), register).problems.join('\n'),
    /missing.*discovery/i);
});
