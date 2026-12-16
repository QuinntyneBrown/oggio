// Acceptance Test
// Traces to: L2-106, L2-109, L2-119
// Description: Check that the detailed designs README matches the requirements, mocks and design system.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { check } from './designs-check.mjs';

test('the feature directory matches L2, the feature designs and the mock manifest', () => {
  assert.deepEqual(check(), []);
});

test('missing score states and requirements cannot hide behind a design exception', () => {
  const original = readFileSync(new URL('../docs/detailed-designs/README.md', import.meta.url), 'utf8');
  const broken = original
    .replace('](../mocks/pages/score-concept/new.html)', '](../mocks/pages/score-concept/default.html)')
    .replace('](../mocks/pages/admin-events/review.html)', '](../mocks/pages/admin-events/default.html)')
    .replace('| [`L2-121`]', '| Missing');
  const problems = check('`L2-120` to `L2-134`\n' + broken);
  assert.ok(problems.includes('L2-121 is in L2 but missing from the requirements matrix'));
  assert.ok(problems.includes('mock state score-concept/new is not in the mock coverage table'));
  assert.ok(problems.includes('mock state admin-events/review is not in the mock coverage table'));
});
