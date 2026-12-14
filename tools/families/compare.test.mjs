import test from 'node:test';
import { strict as assert } from 'node:assert';
import { compare } from './compare.mjs';

const slot = { title: 'Café     CLub', venue: 'Commons', start: '2031-11-02T01:30:00-04:00', end: '2031-11-02T02:30:00-05:00' };
const same = { ...slot, title: 'cafe\u0301 club', start: '2031-11-02T05:30:00Z' };
const later = { ...slot, start: '2031-11-02T01:30:00-05:00' };
const reference = (id, ...reference) => ({ families: [{ id, reference }] });
const observed = (id, ...options) => ({ id, options, eligible: options.length });

test('checks actual family results, repeated local hours, exact venue, end and unique titles in the shortlist', () => {
  const search = { all: true, families: [
    observed('aa', same, later), observed('b', later), observed('c', { ...slot, end: null }),
    observed('d'), observed('e', { ...same, venue: 'Commons 2' }), observed('extra'),
  ] };
  const refs = [reference('aa', later, slot), ...['b', 'c', 'd', 'e'].map(id => reference(id, slot))];
  const report = compare(search, refs);
  assert.equal(report.candidates, 6);
  assert.equal(report.assessed, 5);
  assert.equal(report.exact, 2);
  assert.equal(report.primaryFeatured, 0);
  assert.equal(report.primary, 1);
  assert.deepEqual(report.results[0].checks.map(c => [c.rank, c.featured]), [[2, false], [1, true]]);
  assert.deepEqual(report.results.map(r => r.checks[0].status), ['exact', 'start', 'end', 'absent', 'absent']);
});

test('incomplete reports, duplicate cases and timestamps without offsets fail loudly', () => {
  const search = { all: true, families: [observed('x', slot)] };
  const ref = reference('x', slot);
  assert.throws(() => compare({ ...search, all: false }, [ref]));
  assert.throws(() => compare(search, [ref, ref]));
  assert.throws(() => compare(search, [reference('x', slot, same)]));
  assert.throws(() => compare(search, [reference('other', slot)]));
  assert.throws(() => compare(search, [reference('x', { ...slot, start: '2031-11-02T01:30' })]));
});
