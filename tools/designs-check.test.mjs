// Acceptance Test
// Traces to: L2-106, L2-109, L2-119
// Description: Check that the detailed designs README matches the requirements, mocks and design system.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { check } from './designs-check.mjs';

test('the feature directory matches L2, the feature designs and the mock manifest', () => {
  assert.deepEqual(check(), []);
});
