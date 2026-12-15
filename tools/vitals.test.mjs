// Acceptance Test
// Traces to: L2-099
// Description: The web vitals gate passes within LCP 2.5 s, CLS 0.1 and TBT 200 ms and fails on an over-budget or missing metric.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { checkPage, evaluate, median } from './vitals.mjs';

const report = (lcp, cls, tbt) => ({
  audits: {
    'largest-contentful-paint': { numericValue: lcp },
    'cumulative-layout-shift': { numericValue: cls },
    'total-blocking-time': { numericValue: tbt },
  },
});

test('a report inside every budget passes, including exactly on the limit', () => {
  assert.deepEqual(evaluate(report(1800, 0.02, 90)).failures, []);
  assert.deepEqual(evaluate(report(2500, 0.1, 200)).failures, []);
});

test('each metric over its budget fails and is named', () => {
  assert.match(evaluate(report(2501, 0, 0)).failures[0], /LCP .* over the 2500ms budget/);
  assert.match(evaluate(report(0, 0.11, 0)).failures[0], /CLS/);
  assert.match(evaluate(report(0, 0, 201)).failures[0], /TBT/);
});

test('a missing metric or a runtime error fails', () => {
  const missing = report(1000, 0, 0);
  delete missing.audits['total-blocking-time'];
  assert.deepEqual(evaluate(missing).failures, ['TBT is missing from the report']);
  assert.ok(evaluate({ runtimeError: { code: 'NO_FCP' }, audits: {} }).failures.some((f) => /NO_FCP/.test(f)));
  assert.ok(evaluate(undefined).failures.length >= 3);
});

test('the median of several runs decides, and a run missing a metric counts as missing', () => {
  const runs = [report(2400, 0, 50), report(2700, 0, 50), report(2300, 0, 50)];
  assert.deepEqual(evaluate(median(runs)).failures, []);
  assert.match(evaluate(median([report(2600, 0, 50), report(2700, 0, 50), report(2300, 0, 50)])).failures[0], /LCP/);
  const flaky = report(1000, 0, 50);
  delete flaky.audits['largest-contentful-paint'];
  assert.deepEqual(evaluate(median([report(1000, 0, 50), flaky, report(1000, 0, 50)])).failures, ['LCP is missing from the report']);
});

test('the measured page must be the requested one, not a redirect to setup', () => {
  assert.deepEqual(checkPage({ finalDisplayedUrl: 'http://127.0.0.1:4800/today' }, '/today'), []);
  assert.match(checkPage({ finalDisplayedUrl: 'http://127.0.0.1:4800/' }, '/today')[0], /was \/, not \/today/);
  assert.match(checkPage({}, '/today')[0], /no final URL/);
});
