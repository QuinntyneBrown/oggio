// Unit Test: the families harness is developer tooling for comparing search results.
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import test from 'node:test';
import { browse, browsePage } from './browse.mjs';
import select from './report/filter.cjs';

const show = {
  title: 'Café concert', venue: 'Grand Hall', start: '2032-03-15T00:45:00Z', end: '2032-03-15T01:45:00Z',
  url: 'https://example.com/concert', interests: ['Music', 'Dance'], price: 0, minutes: 12,
  trip: { travelMinutes: 15, leaveBy: '2032-03-15T00:20:00Z', homeAt: '2032-03-15T02:00:00Z' },
};
const walk = {
  title: 'Park tour', venue: 'Park', start: '2032-03-14T14:00:00Z', end: null, minutes: 7,
  url: 'https://example.com/day', interests: ['Music'], price: 0, donationRequested: true,
  programmeWindow: { start: '2032-03-14T13:00:00Z', end: '2032-03-14T18:00:00Z' },
};
function search(...options) {
  return {
    asOf: '2032-03-14T04:30:00Z', all: true, days: 3, inventory: [{ title: 'hidden' }],
    families: [{ id: 'test', zone: 'America/Toronto', from: '2032-03-13', through: '2032-03-15',
      options, eligible: options.length }],
  };
}

test('creates a local search from complete results without reviews, profiles or an inventory', () => {
  const data = browse(search(show, walk));
  assert.equal(data.families[0].id, 'test');
  assert.equal(data.families[0].options[0].date, '2032-03-14');
  assert.deepEqual(data.families[0].options.map(o => o.rank), [1, 2]);
  assert.deepEqual(browse(search()).families[0].options, []);
  const noExtras = search(show);
  delete noExtras.inventory;
  assert.equal(browse(noExtras).families[0].options.length, 1);
});

test('keeps the original rank while combining local dates, all topics, words and explicit finishes', () => {
  const options = browse(search(walk, show)).families[0].options;
  const ranks = filters => select(options, filters).map(x => x.rank);
  assert.deepEqual(ranks({ interests: ['Dance', 'Music'], date: '2032-03-14', query: 'Hall CAFE' }), [2]);
  assert.deepEqual(ranks({ interests: ['Music', 'Nature'] }), []);
  assert.deepEqual(ranks({ known: true }), [2]);
  assert.deepEqual(ranks({ free: true }), [2]);
  assert.deepEqual(ranks({ date: '2032-03-15' }), []);
  assert.deepEqual(ranks({ minutes: 12 }), [1]);
  assert.deepEqual(ranks({ minutes: 0 }), []);
  const [branch] = browse(search({ ...show, publisherVenue: 'Centre des aînés' })).families[0].options;
  assert.deepEqual(select([branch], { query: 'aines' }), [branch]);
  assert.deepEqual(select([{ ...show, price: null }], { free: true }), []);
});

test('checks leave-by including padding and early arrival, registration and unpadded trips', () => {
  const late = { ...show, registerBy: '2032-03-15T00:15:00Z' };
  const options = browse(search(late, show, { ...show, trip: null })).families[0].options;
  const remaining = time => select(options, { upcoming: true }, Date.parse('2032-03-15T' + time + ':00Z')).map(o => o.rank);
  assert.deepEqual(remaining('00:14'), [1, 2, 3]);
  assert.deepEqual(remaining('00:15'), [2, 3]);
  assert.deepEqual(remaining('00:21'), [3]);
  assert.deepEqual(remaining('00:34'), []);
});

test('sorts before collapsing repeated titles and never changes the input list', () => {
  const options = browse(search(show, walk, { ...walk, title: ' CAFÉ  concert ' })).families[0].options;
  assert.deepEqual(select(options, { order: 'soon', distinct: true }).map(o => o.rank), [2, 3]);
  assert.deepEqual(select(options, { order: 'short' }).map(o => o.rank), [2, 3, 1]);
  assert.deepEqual(select(options, { distinct: true }).map(o => o.rank), [1, 2]);
  assert.deepEqual(options.map(o => o.rank), [1, 2, 3]);
});

test('follows each family’s local date as the search rolls into another year', () => {
  const s = search({ ...walk, programmeWindow: undefined, start: '2034-01-01T02:00:00Z' });
  s.asOf = '2034-01-01T01:00:00Z';
  s.days = 1;
  Object.assign(s.families[0], { from: '2033-12-31', through: '2033-12-31' });
  s.families.push({ ...s.families[0], zone: 'Europe/Paris', from: '2034-01-01', through: '2034-01-01', id: 'other' });
  assert.deepEqual(browse(s).families.map(f => f.options[0].date), ['2033-12-31', '2034-01-01']);
});

test('rejects missing, repeated or incomplete groups and impossible event facts', () => {
  const s = search(show);
  const [row] = s.families;
  for (const bad of [{ ...s, all: false }, { ...s, families: [] }, { ...s, families: [row, row] },
    ...[{ zone: 'unknown' }, { eligible: 0 }, { through: '2032-03-12' }, { from: '2032-03-14' }]
      .map(change => ({ ...s, families: [{ ...row, ...change }] })),
    ...[{ start: '2032-03-15' }, { end: show.start }, { registerBy: 'yesterday' }, { price: -1 },
      { minutes: -1 }, { minutes: 12.3 }, { trip: { travelMinutes: 6, leaveBy: show.end } },
      { trip: { ...show.trip, homeAt: show.start } }, { interests: [] }, { end: null }]
      .map(change => search({ ...show, ...change }))]) assert.throws(() => browse(bad));
});

test('exports aliases and travel modes only when supplied, validates credits and keeps scripts inert', () => {
  const profiles = 'id\thome\tfamily\tmode\tgoal\r\ntest\thidden\tFern\twalk\thidden\r\n';
  const hostile = { ...show, title: '</script><img src=x>', organizerUrl: 'javascript:bad', secret: 'hidden' };
  const s = search(hostile);
  const credit = { address: 'https://example.com/about', label: 'Open data', internal: 'hidden' };
  const data = browse(s, profiles, [credit]);
  const html = browsePage(data);
  assert.doesNotMatch(html, /<img src=x|javascript:bad|"hidden"|<script [^>]*src=/);
  assert.equal(data.families[0].family, 'Fern');
  assert.equal(data.families[0].mode, 'walk');
  assert.equal(data.credits[0].label, 'Open data');
  assert.equal(JSON.parse(html.match(/id="study" type="application\/json">([\s\S]+?)<\/script>/)[1])
    .families[0].options[0].title, hostile.title);
  for (const tag of ['style', 'script']) {
    const content = html.match(new RegExp('<' + tag + '>([\\s\\S]*?)</' + tag + '>'))[1];
    assert.ok(html.includes("'sha256-" + createHash('sha256').update(content).digest('base64') + "'"));
  }
  for (const tsv of ['', profiles.replace('test', 'x'), profiles + profiles.split('\r\n')[1],
    profiles.replace('walk', 'foo')]) assert.throws(() => browse(s, tsv));
  assert.throws(() => browse(s, profiles, [{ ...credit, address: 'file:///temp/a' }]));
});
