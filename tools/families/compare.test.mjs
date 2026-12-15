import test from 'node:test';
import { strict as assert } from 'node:assert';
import { compare, shortlistIndices } from './compare.mjs';

const slot = { title: 'Café     CLub', venue: 'Commons', start: '2031-11-02T01:30:00-04:00', end: '2031-11-02T02:30:00-05:00' };
const same = { ...slot, title: 'cafe\u0301 club', start: '2031-11-02T05:30:00Z' };
const later = { ...slot, start: '2031-11-02T01:30:00-05:00' };
const reference = (id, ...reference) => ({ families: [{ id, reference }] });
const observed = (id, ...options) => ({ id, options, eligible: options.length });

test('an accent variant with identical session terms occupies one slot and earns only exact credit', () => {
  const accented = { ...same, minAge: 6, maxAge: 11, price: 0 };
  const plain = { ...slot, title: 'Cafe Club', minAge: 6, maxAge: 11, price: 0 };
  const third = { ...slot, title: 'Workshop' };
  const fourth = { ...slot, title: 'Stories' };
  const options = [accented, plain, third, fourth];
  assert.deepEqual(shortlistIndices(options), [0, 2, 3]);
  const score = (...items) => compare({ all: true, families: [observed('one', ...items)] },
    [reference('one', plain, fourth)]);
  assert.equal(score(accented).exact, 0);
  assert.deepEqual(score(...options).results[0].checks.map(c => [c.rank, c.featured]), [[2, false], [4, true]]);
  for (const delta of [{ price: 1 }, { minAge: 5 }, { maxAge: 9 }, { venue: 'Annex' },
    { end: null }, { start: later.start }, { end: '2031-11-02T03:30:00-05:00' }, { title: 'Cafe-Club' }])
    assert.deepEqual(shortlistIndices([accented, { ...plain, ...delta }]), [0, 1]);
});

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
  assert.equal(report.unique, 2);
  assert.equal(report.uniqueExact, 2);
  assert.equal(report.uniqueForEveryFamily, 1);
  assert.equal(report.uniqueWithoutEnd, 0);
  assert.equal(report.primaryFeatured, 0);
  assert.equal(report.primary, 1);
  assert.deepEqual(report.results[0].checks.map(c => [c.rank, c.featured]), [[2, false], [1, true]]);
  assert.deepEqual(report.results.map(r => r.checks[0].status), ['exact', 'start', 'end', 'absent', 'absent']);
});

test('rejects impossible dates and compares the full timestamp even below a millisecond', () => {
  const tiny = { ...same, start: '2031-11-02T05:30:00.0000001Z' };
  const search = { all: true, families: [observed('x', tiny), observed('y', same)] };
  assert.equal(compare(search, [reference('x', slot)]).exact, 0);
  assert.throws(() => compare(search, [reference('x', slot), reference('y', { ...slot, end: null })]));
  for (const start of ['2031-02-29T10:30Z', '2031-11-02T24:00Z', '2031-11-02T06:00-14:15', 'xT05:30:00Z'])
    assert.throws(() => compare(search, [reference('x', { ...slot, start })]));
  assert.equal(compare(search, [reference('y', { ...slot, end: null })]).uniqueWithoutEnd, 1);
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

test('reports organizer link evidence only for the same unambiguous named session, outside strict totals', () => {
  const request = { ...slot, title: 'Starlight & Snow', url: 'https://museum.example/shows/starlight-snow' };
  const result = { ...same, title: 'Starlight & Snow at Commons', organizerUrl: request.url };
  const measure = (target, ...rows) => compare({ all: true, families: [observed('x', ...rows)] },
    [reference('x', target)]);
  const report = measure(request, result);
  assert.equal(report.exact, 0);
  assert.equal(report.publisher.confirmed, 0);
  assert.equal(report.organizerOnly, 1);
  assert.equal(report.results[0].checks[0].organizerRank, 1);
  assert.equal(measure(request, { ...result, title: request.title }).organizerOnly, 0);
  assert.equal(measure(request, result, result).organizerOnly, 0);
  for (const change of [{ title: 'Starlight' }, { title: 'Starlight & Snow Preview' }, { venue: 'Other' },
    { start: later.start }, { end: null }, { organizerUrl: request.url + '/other' }]) {
    assert.equal(measure(request, { ...result, ...change }).organizerOnly, 0);
  }
  for (const url of ['https://museum.example/shows/admissions', 'https://museum.example/starlight-snow',
    'https://museum.example/shows/starlight-snow?session=1']) {
    assert.equal(measure({ ...request, url }, { ...result, organizerUrl: url }).organizerOnly, 0);
  }
  assert.equal(measure({ ...request, end: null }, result).organizerOnly, 0);
});

test('the separate publisher count requires original branch, link, title and all known times', () => {
  const request = { ...slot, url: 'https://example.org/programmes/456' };
  const candidate = { ...same, publisherVenue: slot.venue, venue: 'Commons Library, Town', url: request.url };
  const measure = (row, target = request) => compare({ all: true, families: [observed('x', row)] },
    [reference('x', target)]);
  const result = measure(candidate);
  assert.equal(result.exact, 0);
  assert.equal(result.uniqueExact, 0);
  assert.equal(result.publisher.originalOnly, 1);
  assert.equal(result.publisher.confirmed, 1);
  assert.equal(result.publisher.primaryFirst, 1);
  assert.equal(result.publisher.primaryFeatured, 1);
  assert.equal(result.publisher.uniqueForEveryFamily, 1);
  assert.equal(measure({ ...candidate, venue: slot.venue }).publisher.originalOnly, 0);
  for (const change of [{ url: request.url + '7' }, { publisherVenue: 'Commons East' }, { title: 'Different' },
    { end: null }, { start: later.start }])
    assert.equal(measure({ ...candidate, ...change }).publisher.confirmed, 0);
  for (const url of ['https://example.org/', 'http://example.org/event/1', undefined, '/event/1'])
    assert.equal(measure({ ...candidate, url }, { ...request, url }).publisher.confirmed, 0);
});
