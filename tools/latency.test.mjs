// Acceptance Test
// Traces to: L2-097, L2-323
// Description: Check the latency report fails on a missing or short sample or an over-budget p95 and passes a complete run within budget.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { SAMPLES, budgets, durations, evaluate, percentile } from './latency.mjs';

const run = (today, forecast, step, plan) => ({
  ...Object.fromEntries(Object.keys(budgets).map((key) => [key, Array(SAMPLES).fill(1)])),
  today: Array(SAMPLES).fill(today), forecast: Array(SAMPLES).fill(forecast), step: Array(SAMPLES).fill(step), plan: Array(SAMPLES).fill(plan),
});

test('the percentile is the nearest rank', () => {
  const samples = Array.from({ length: 200 }, (_, i) => i + 1);
  assert.equal(percentile(samples, 0.95), 190);
  assert.equal(percentile([5], 0.95), 5);
  assert.equal(percentile([3, 1, 2], 0.5), 2);
});

test('a complete run within every budget passes, and on-limit values pass', () => {
  assert.deepEqual(evaluate(run(10, 20, 3, 2)).failures, []);
  assert.deepEqual(evaluate(run(300, 800, 200, 200)).failures, []);
});

test('an over-budget p95 fails by path', () => {
  for (const [key, over] of [['today', 301], ['forecast', 801], ['step', 201], ['plan', 201],
    ['similarFirst', 501], ['similarAgain', 51], ['similarFamily', 1001]]) {
    const results = run(10, 10, 10, 10);
    results[key] = Array(SAMPLES).fill(over);
    const { failures } = evaluate(results);
    assert.equal(failures.length, 1, key);
    assert.ok(failures[0].includes(budgets[key].label) && failures[0].includes('over'), failures[0]);
  }
});

test('the p95 ignores the slowest ten samples but not the eleventh', () => {
  const results = run(10, 10, 10, 10);
  results.step = [...Array(190).fill(10), ...Array(10).fill(5000)];
  assert.deepEqual(evaluate(results).failures, []);
  results.step = [...Array(189).fill(10), ...Array(11).fill(5000)];
  assert.equal(evaluate(results).failures.length, 1);
});

test('a short, long, missing or invalid sample set fails', () => {
  for (const bad of [Array(199).fill(1), Array(201).fill(1), undefined, [...Array(199).fill(1), 'slow'], [...Array(199).fill(1), -1]]) {
    const results = run(10, 10, 10, 10);
    results.plan = bad;
    assert.match(evaluate(results).failures[0], /expected 200 successful samples/);
  }
});

test('a non-finite server duration invalidates the run even in the slowest ten', () => {
  const results = run(10, 10, 10, 10);
  results.plan[199] = Infinity;
  assert.equal(evaluate(results).failures.length, 1);
});

test('only successful completion events on the measured method and path count', () => {
  const forecast = { Method: 'GET', Path: '/api/forecast', QueryString: '?days=30', ElapsedMilliseconds: 7, StatusCode: 200 };
  const plan = { ...forecast, Method: 'PUT', Path: '/api/commitments/123', QueryString: '' };
  const events = [forecast, { ...forecast, QueryString: '?days=7' }, plan, { ...plan, Method: 'GET' }];
  assert.deepEqual(durations(events, budgets.forecast.label), [7]);
  assert.deepEqual(durations(events, budgets.plan.label), [7]);
  assert.throws(() => durations([{ ...plan, StatusCode: 429 }], budgets.plan.label), /Unsuccessful/);
  const similar = { ...forecast, Path: '/api/events/0123456789abcdef/recommendations', QueryString: '' };
  assert.deepEqual(durations([similar, { ...similar, Path: '/api/events/0123456789abcdef' }], budgets.similarAgain.label), [7]);
});
