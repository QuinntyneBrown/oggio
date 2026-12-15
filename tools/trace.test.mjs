// Acceptance Test
// Traces to: L2-106
// Description: Verify the trace report flags missing headers, unknown IDs and body-only references, and lists uncovered implemented requirements.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { readFileSync } from 'node:fs';
import { analyse, collect, failures, parseHeader, parseSpec } from './trace.mjs';

const spec = parseSpec(`## L2-001: One\n**Status:** Implemented (x)\n## L2-002: Two\n**Status:** Gap\n## L2-003: Three\n**Status:** Implemented\n`);
const file = (suite, path, source) => ({ suite, path, source });
const good = '// Acceptance Test\n// Traces to: L2-001, L2-002\n// Description: ok.\n[Fact] body';

test('the spec yields every ID and the implemented subset', () => {
  assert.deepEqual([...spec.all], ['L2-001', 'L2-002', 'L2-003']);
  assert.deepEqual([...spec.implemented], ['L2-001', 'L2-003']);
});

test('a valid header with several IDs passes', () => {
  assert.deepEqual(parseHeader(good, spec.all), { ids: ['L2-001', 'L2-002'], problems: [] });
});

test('a missing header is reported', () => {
  assert.match(parseHeader('using System;', spec.all).problems[0], /Acceptance Test/);
});

test('an unknown ID is reported', () => {
  const r = parseHeader('// Acceptance Test\n// Traces to: L2-001, L2-999\n// Description: x', spec.all);
  assert.deepEqual(r.problems, ['unknown ID L2-999']);
});

test('a body-only reference does not count', () => {
  const r = parseHeader('// Acceptance Test\n// Description: x\n// Traces to: L2-001', spec.all);
  assert.equal(r.ids.length, 0);
  assert.ok(r.problems.length);
});

test('offenders and uncovered implemented IDs are reported separately', () => {
  const r = analyse([file('xUnit', 'a.cs', good), file('Vitest', 'b.spec.ts', 'no header')], spec);
  assert.deepEqual(r.offenders.map((o) => o.path), ['b.spec.ts']);
  assert.deepEqual(r.uncovered, ['L2-003']);
  assert.equal(r.distinct, 2);
  assert.equal(r.perSuite.xUnit.files, 1);
});

test('a unit-only file is counted apart and claims no coverage', () => {
  const r = analyse([file('Vitest', 'c.spec.ts', '// Unit Test: parser helper.\nbody'), file('xUnit', 'a.cs', good)], spec);
  assert.deepEqual(r.offenders, []);
  assert.equal(r.perSuite.Vitest.units, 1);
  assert.equal(r.perSuite.Vitest.files, 0);
  assert.deepEqual([...r.perSuite.xUnit.ids], ['L2-001', 'L2-002']);
});

test('an xUnit helper with no tests is neither reported nor counted as coverage', () => {
  const r = analyse([file('xUnit', 'Clock.cs', 'class Clock {}'), file('xUnit', 'a.cs', good)], spec);
  assert.deepEqual(r.offenders, []);
  assert.equal(r.perSuite.xUnit.helpers, 1);
  assert.equal(r.perSuite.xUnit.files, 1);
});

test('a complete fixture passes the gate', () => {
  assert.deepEqual(failures(analyse([file('xUnit', 'a.cs', good), file('xUnit', 'b.cs', good.replace('L2-001, L2-002', 'L2-003'))], spec)), []);
});

test('the gate names the file with a bad header and the requirement nobody traces to', () => {
  const messages = failures(analyse([file('Vitest', 'x/b.spec.ts', 'no header'), file('xUnit', 'a.cs', good.replace('L2-001, L2-002', 'L2-001, L2-777'))], spec));
  assert.ok(messages.some((m) => m.startsWith('x/b.spec.ts: missing "// Acceptance Test"')), messages.join('\n'));
  assert.ok(messages.some((m) => m === 'a.cs: unknown ID L2-777'), messages.join('\n'));
  assert.ok(messages.some((m) => m.startsWith('L2-003 is Implemented') && m.includes('no acceptance test')), messages.join('\n'));
});

test('the real repository passes, and removing a trace from it fails with that ID', () => {
  const real = parseSpec(readFileSync(new URL('../docs/specs/L2.md', import.meta.url), 'utf8'));
  const files = collect();
  assert.deepEqual(failures(analyse(files, real)), []);
  // Delete every mention of one requirement from the headers, as if its test had lost the trace.
  const id = 'L2-108';
  const stripped = files.map((f) => ({ ...f, source: f.source.replace(/^(\/\/ Traces to:.*)$/m, (line) => line.replace(new RegExp(`\\b${id}\\b,?\\s*`), '')) }));
  const messages = failures(analyse(stripped, real));
  assert.ok(messages.some((m) => m.startsWith(id + ' is Implemented')), messages.join('\n'));
});
