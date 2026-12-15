// Unit Test: the families harness is developer tooling for its reports.
import assert from 'node:assert/strict';
import test from 'node:test';
import { report, study } from './report.mjs';

const first = {
  title: 'Night walk', venue: 'Lodge', start: '2038-05-11T18:00:00-04:00', end: '2038-05-11T19:30:00-04:00',
  minutes: 12, url: 'https://example.org/events/night-walk', price: 0,
};
const second = { ...first, title: 'Creek walk', start: '2038-05-12T18:00:00-04:00',
  end: null, url: 'https://example.org/events/creek-walk' };

function search(...options) {
  return { asOf: '2038-05-09T18:00:00Z', all: true, days: 7, families: [
    { id: 'h1', zone: 'America/Toronto', from: '2038-05-09', through: '2038-05-15', options, eligible: options.length },
  ] };
}

function panel(...reference) {
  return { families: [{ id: 'h1', family: 'Cedar', home: 'Example', minutes: '20', goal: 'See owls.',
    seconds: 923, reference, judgement: 'The trail is short.' }] };
}

test('reviewed journeys use their own minutes even for a miss or a different automated estimate', () => {
  const trip = { travelMinutes: 20, leaveBy: '2038-05-11T17:40:00-04:00', homeAt: '2038-05-11T19:50:00-04:00' };
  const row = { search: search({ ...first, minutes: 20, trip }), references: [panel(first, second)],
    extras: [{ h1: { optional: { ...second, minutes: 7 } } }] };
  const view = options => study({ rounds: [{ ...row, ...options }] }).rounds[0];
  const original = view({});
  assert.equal(original.rows[0].picks[0].event.reviewTrip, undefined);
  const result = view({ reviewArrivalMinutes: 15 });
  assert.deepEqual(result.score, original.score);
  const { picks, suggestions, extra } = result.rows[0];
  assert.deepEqual(picks[0].event.reviewTrip,
    { arrival: 15, leaveBy: '2038-05-11T21:33:00.000Z', homeAt: '2038-05-11T23:42:00.000Z' });
  assert.deepEqual(picks[1].event.reviewTrip, { arrival: 15, leaveBy: '2038-05-12T21:33:00.000Z' });
  assert.deepEqual(extra.event.reviewTrip, { arrival: 15, leaveBy: '2038-05-12T21:38:00.000Z' });
  assert.equal(suggestions[0].reviewTrip, undefined);
  assert.deepEqual(suggestions[0].trip, trip);
  assert.deepEqual(picks[0].actual.trip, trip);
});

test('trip estimates cross offset changes using elapsed time and reject invalid allowances', () => {
  const event = { ...first, start: '2030-03-10T01:50:00-05:00', end: '2030-03-10T03:30:00-04:00' };
  const run = (arrival, choice = event) => study({ rounds: [{ search: search(), references: [panel(choice)],
    reviewArrivalMinutes: arrival }] }).rounds[0].rows[0].picks[0].event;
  assert.deepEqual(run(0).reviewTrip, { arrival: 0, leaveBy: '2030-03-10T06:38:00.000Z', homeAt: '2030-03-10T07:42:00.000Z' });
  assert.equal(run(10, { ...event, minutes: null }).reviewTrip, undefined);
  for (const n of [241, -1, 0.5, '10']) {
    assert.throws(() => run(n), /allowance/);
    assert.throws(() => run(0, { ...event, minutes: n }), /travel time/);
  }
});

test('shows source credits only as validated, distinct public links and text', () => {
  const source = { label: 'Municipal calendar', address: 'https://calendar.example/terms', summary: '© Publisher' };
  const run = credits => study({ credits, rounds: [{ search: search(first), references: [panel(first)] }] });
  const data = run([{ ...source, localFile: 'hidden' }]);
  assert.deepEqual(data.credits, [source]);
  assert.deepEqual(data.rounds, run().rounds);
  for (const value of [source, [source, source], [{ ...source, address: 'file:///temp' }],
    [{ ...source, address: 'https://secret@example.org' }], [{ ...source, summary: {} }]]) {
    assert.throws(() => run(value), /credits|evidence/);
  }
});

test('shows filtered occurrences without embedding the calendar or giving match credit', () => {
  const inventory = [first, { ...second, title: 'unreviewed calendar item' }];
  const raw = { ...search(), inventory, listings: 2 };
  const sample = study({ rounds: [{ search: raw, references: [panel(first)] }] });
  const r = sample.rounds[0];
  assert.equal(r.score.exact, 0);
  assert.equal(r.score.calendar.filtered, 1);
  assert.equal(r.rows[0].picks[0].check.calendar, 'exact');
  assert.equal(r.rows[0].picks[0].actual, undefined);
  assert.doesNotMatch(JSON.stringify(sample), /unreviewed calendar item/);
});

test('reports only the audience check, without leaking unpublished inventory or a recommendation', () => {
  const pendingAudience = [{ ...first, url: 'https://example.org/calendar/pending' },
    { ...first, title: 'unreviewed schedule' }];
  const raw = { ...search(), inventory: [], listings: 0, pendingAudience };
  const sample = study({ rounds: [{ search: raw, references: [panel(first)] }] });
  const r = sample.rounds[0];
  assert.equal(r.score.calendar.pendingAudience, 1);
  assert.equal(r.score.calendar.confirmed, 0);
  assert.equal(r.score.publisher.confirmed, 0);
  assert.equal(r.rows[0].picks[0].check.pendingAudience, true);
  assert.equal(r.rows[0].picks[0].actual, undefined);
  assert.deepEqual(r.rows[0].suggestions, []);
  assert.doesNotMatch(JSON.stringify(sample), /unreviewed schedule|calendar\/pending/);
});

test('keeps programme hours separate from missing or different session ends', () => {
  const programmeWindow = { start: first.start, end: first.end };
  const row = { ...first, end: null, programmeWindow: { ...programmeWindow, private: 'private' } };
  const view = option => study({ rounds: [{ search: search(option), references: [panel(first)] }] }).rounds[0];
  const result = view(row);
  assert.equal(result.score.exact, 0);
  assert.equal(result.score.publisher.confirmed, 0);
  const pick = result.rows[0].picks[0];
  assert.equal(pick.check.status, 'end');
  assert.equal(pick.check.rank, null);
  assert.equal(pick.check.unconfirmedEndRank, 1);
  assert.deepEqual(pick.actual.programmeWindow, programmeWindow);
  assert.equal(pick.actual.end, undefined);
  const later = view({ ...row, end: '2038-05-11T20:30:00-04:00' }).rows[0].picks[0];
  assert.equal(later.check.unconfirmedEndRank, undefined);
  assert.equal(later.actual, undefined);
  assert.throws(() => view({ ...row, programmeWindow: { start: second.start, end: first.end } }), /programme hours/);
});

test('keeps a plan for an earlier day out of the departure backup count and match score', () => {
  const primary = { ...second, venue: 'Farm', end: '2038-05-12T19:00:00-04:00' };
  const result = search(primary, first);
  const run = () => study({ rounds: [{ search: result, references: [panel(first)] }] }).rounds[0];
  const before = run();
  const [row] = result.families;
  result.backupMinutes = 15;
  row.earlierChoice = { rank: 2, leaveBy: '2038-05-11T17:48:00-04:00', fallbackLeaveBy: '2038-05-12T17:48:00-04:00',
    option: { ...first, note: 'hidden' }, private: 'hidden' };
  const after = run();
  assert.deepEqual(after.score, before.score);
  assert.equal(after.rows[0].backup.event, undefined);
  assert.deepEqual(after.rows[0].backup.earlier.event, after.rows[0].suggestions[1]);
  assert.doesNotMatch(JSON.stringify(after), /hidden/);
  row.backup = row.earlierChoice;
  assert.throws(run, /Invalid backup/);
  delete row.backup;
  row.earlierChoice.fallbackLeaveBy = row.earlierChoice.leaveBy;
  assert.throws(run, /Invalid backup/);
});

test('shows a change of plan from its actual rank without changing the score or copying arbitrary fields', () => {
  const alternative = { ...second, venue: 'Farm', end: '2038-05-12T19:00:00-04:00' };
  const result = search(first, alternative);
  const run = () => study({ rounds: [{ search: result, references: [panel(first)] }] }).rounds[0];
  const before = run();
  assert.equal(before.rows[0].backup, undefined);
  result.backupMinutes = 15;
  const [row] = result.families;
  assert.deepEqual(run().rows[0].backup, { delay: 15 });
  row.backup = { rank: 2, decisionAt: '2038-05-11T17:48:00-04:00', leaveBy: '2038-05-12T17:48:00-04:00',
    option: { ...alternative, note: 'hidden' }, private: 'hidden' };
  const after = run();
  assert.deepEqual(after.score, before.score);
  assert.deepEqual(after.rows[0].backup.event, after.rows[0].suggestions[1]);
  assert.doesNotMatch(JSON.stringify(after), /hidden/);
  row.backup.rank = 1;
  assert.throws(run, /Invalid backup/);
  row.backup.rank = 2;
  row.backup.option.url = 'https://another.example/';
  assert.throws(run, /Invalid backup/);
  row.backup.option = alternative;
  row.backup.leaveBy = row.backup.decisionAt;
  assert.throws(run, /Invalid backup/);
});

test('keeps conflicting times and the alternative link separate from confirmation', () => {
  const startConflict = { otherStart: '2038-05-11T15:00:00-04:00', page: 'https://guide.example/activities/' };
  const disputed = { ...first, startConflict };
  const sample = study({ rounds: [{ search: search(disputed, second), references: [panel(first, second)] }] });
  const row = sample.rounds[0].rows[0];
  assert.deepEqual(row.picks[0].actual.conflict, startConflict);
  assert.equal(row.picks[0].actual.secondSource, undefined);
  assert.equal(row.suggestions[1].conflict, undefined);
});

test('shows walking estimates and map credit without exporting coordinates or map inputs', () => {
  const mapped = { ...first, walking: { usualMinutes: 9, pathMinutes: 12, latitude: 44.0301 } };
  const missing = { ...second, walking: { usualMinutes: 12, pathMinutes: null, origin: 'hidden' } };
  const walkingMap = {
    attribution: 'Map contributors', file: '/local/private.geojsonseq', terms: 'https://map.example/license',
    notice: 'Check crossings.',
  };
  const sample = study({ rounds: [{ search: { ...search(mapped, missing), walkingMap },
    references: [panel(first, second)] }] });
  const round = sample.rounds[0];
  assert.deepEqual(round.walkingMap, { attribution: 'Map contributors', terms: walkingMap.terms, notice: walkingMap.notice });
  assert.deepEqual(round.rows[0].picks[0].actual.walking, { usualMinutes: 9, pathMinutes: 12 });
  assert.deepEqual(round.rows[0].suggestions[1].walking, { usualMinutes: 12, pathMinutes: null });
  assert.doesNotMatch(JSON.stringify(sample), /44\.0301|hidden|private\.geojsonseq/);
});

test('retains booking deadlines independently of the scheduled start and end', () => {
  const registerBy = '2038-05-10T17:00:00-04:00';
  const publisherUpdatedAt = '2038-04-05T16:00:00Z';
  const snapshot = study({ rounds: [{ search: search({ ...first, registerBy, publisherUpdatedAt }), references: [panel(first)] }] });
  const row = snapshot.rounds[0].rows[0];
  assert.equal(row.picks[0].actual.registerBy, registerBy);
  assert.equal(row.picks[0].actual.publisherUpdatedAt, publisherUpdatedAt);
  assert.equal(row.picks[0].actual.verifiedAt, undefined);
  assert.equal(row.picks[0].actual.start, first.start);
  assert.equal(row.picks[0].actual.end, first.end);
});

test('scores moving, fixed and previous snapshots separately without treating a publisher label as exact', () => {
  const located = { ...second, venue: 'Mountain Lodge', publisherVenue: 'Lodge' };
  const data = study({ baseline: search(), rounds: [
    { search: search(first), references: [panel(first, second)] },
    { search: search(first, located), references: [panel(second)],
      extras: [{ h1: { optional: first, kind: 'Nearby', when: 'Try this if the trail is open.' } }] },
  ] });
  const [a, b] = data.rounds;
  assert.equal(data.profiles[0].family, 'Cedar');
  assert.equal(a.score.primaryFirst, 1);
  assert.equal(a.before.exact, 0);
  assert.equal(b.fixed.expected, 2);
  assert.equal(b.fixed.exact, 1);
  assert.equal(b.previous.expected, 1);
  assert.equal(b.previous.exact, 0);
  assert.equal(b.score.expected, 1);
  assert.equal(b.score.exact, 0);
  assert.equal(b.score.publisher.originalOnly, 1);
  assert.equal(b.rows[0].picks[0].check.originalRank, 2);
  assert.equal(b.rows[0].picks[0].actual.venue, 'Mountain Lodge');
  assert.equal(b.rows[0].extra.event.title, 'Night walk');
  assert.equal(b.rows[0].suggestions[0].title, 'Night walk');
  assert.equal(b.timing.minimum, 923);
  assert.equal(b.timing.total, 923);
});

test('keeps exactly the first three distinct titles and records when frozen choices have elapsed', () => {
  const repeated = { ...first, start: second.start, end: null, title: ' NIGHT   WALK ' };
  const third = { ...second, title: 'Workshop' };
  const data = study({ rounds: [
    { search: search(first), references: [panel(first)] },
    { search: { ...search(repeated, { ...second, title: 'Night walk' }, second, third, { ...third, title: 'Fourth' }),
      asOf: '2038-05-12T17:00:00Z' }, references: [panel(third)] },
  ] });
  assert.equal(data.rounds[1].fixed.started, 1);
  assert.equal(data.rounds[1].score.primaryFirst, 0);
  assert.equal(data.rounds[1].score.primaryFeatured, 1);
  assert.deepEqual(data.rounds[1].rows[0].suggestions.map(x => x.title), [repeated.title, second.title, third.title]);
});

test('records retry gains and losses without replacing the first measurement or previous result', () => {
  const retryTime = '2038-05-09T18:10:00Z';
  const data = study({ rounds: [{
    search: search(first), references: [panel(first, second)],
    measurement: { traffic: { Requests: 30 }, health: { ok: 3, drop: 1 } },
    retry: { change: 'Park calendar', search: { ...search(second), asOf: retryTime },
      measurement: { asOf: retryTime, traffic: { Requests: 2 } } },
  }, { search: { ...search(second), asOf: '2038-05-09T19:00:00Z' }, references: [panel(first)] }] });
  const [a, b] = data.rounds;
  assert.equal(a.measurement.health.drop, 1);
  assert.equal(a.measurement.traffic.Requests, 30);
  assert.equal(a.retry.measurement.traffic.Requests, 2);
  assert.equal(a.retry.score.exact, 1);
  assert.equal(a.retry.gained, 1);
  assert.equal(a.retry.lost, 1);
  assert.equal(a.rows[0].suggestions[0].title, first.title);
  assert.equal(a.rows[0].picks[0].retry.rank, null);
  assert.equal(a.rows[0].picks[1].retry.rank, 1);
  assert.equal(b.previous.primaryFirst, 1);
  assert.equal(b.score.exact, 0);
});

test('rejects a retry before the original search or with different days, zones or families', () => {
  const original = { search: search(first), references: [panel(first)] };
  const next = { ...search(second), asOf: '2038-05-09T18:01:00Z' };
  const run = (search, measurement) => study({ rounds: [{ ...original, retry: { search, measurement } }] });
  assert.throws(() => run(search(first)), /retry/i);
  assert.throws(() => run(next, { start: '2038-05-09T17:59:00Z' }), /retry/i);
  assert.throws(() => run({ ...next, days: 8 }), /retry/i);
  assert.throws(() => run({ ...next, families: [{ ...next.families[0], zone: 'UTC' }] }), /retry/i);
  assert.throws(() => run({ ...next, families: [...next.families, { ...next.families[0], id: 'h2' }] }), /retry/i);
  assert.throws(() => study({ rounds: [{ ...original, retry: { search: next } }, original] }), /sort/i);
});

test('rejects missing observations, inconsistent households and references dated after a run', () => {
  const configured = { search: search(first), references: [panel(first)] };
  assert.throws(() => study({ rounds: [] }), /round/i);
  assert.throws(() => study({ rounds: [{ ...configured, search: { ...search(), all: false } }] }), /--all/);
  const changed = panel(first);
  changed.families[0].minutes = '5';
  assert.throws(() => study({ rounds: [configured, { ...configured, references: [changed] }] }), /profile/i);
  const extra = { ...configured, search: { ...search(), families: [
    ...search().families, { id: 'h2', eligible: 0, options: [] },
  ] } };
  assert.throws(() => study({ rounds: [extra] }), /family|families/i);
  assert.throws(() => study({ rounds: [{ ...configured, references: [
    { ...panel(first), through: '2038-05-10T01:00:00Z' },
  ] }] }), /after/i);
  assert.throws(() => study({ rounds: [{ ...configured, measurement: { asOf: '2037-01-01T00:00:00Z' } }] }), /measurement/i);
  assert.throws(() => study({ rounds: [{ ...configured,
    references: [{ ...panel(first), through: '2038-05-09T17:55:00Z' }],
    measurement: { start: '2038-05-09T17:54:00Z' } }] }), /after the refresh/i);
  assert.throws(() => study({ rounds: [{ ...configured, measurement: { traffic: { Requests: -1 } } }] }), /measurement/i);
  assert.throws(() => study({ rounds: [{ ...configured, extras: [{ h2: { optional: second } }] }] }), /extra/i);
});

test('a venue calendar can help locate a reissued event without confirming it', () => {
  const venueCalendarUrl = 'https://example.org/events?locations=NE';
  const data = study({ rounds: [{ search: search({ ...first, venueCalendarUrl }),
    references: [panel(first, { ...second, url: venueCalendarUrl })] }] });
  const [round] = data.rounds;
  assert.equal(round.score.exact, 1);
  assert.equal(round.score.organizerOnly, 0);
  assert.equal(round.rows[0].suggestions[0].venueCalendar, venueCalendarUrl);
  assert.equal(round.rows[0].picks[0].actual.url, first.url);
  assert.equal(round.rows[0].picks[0].actual.venueCalendar, venueCalendarUrl);
  assert.equal(round.rows[0].picks[0].actual.secondSource, undefined);
});

test('a venue advisory is separate from events and costs keep partial and missing feeds visible', () => {
  const related = { title: 'First session', start: '2038-05-10T18:00:00-04:00', url: 'https://example.org/earlier' };
  const data = study({ rounds: [{ search: search({ ...first, earlierPart: related }), references: [panel(first)],
    extras: [{ h1: { url: 'https://example.org/venue', when: 'Check notices before leaving.' } }],
    measurement: { start: '2038-05-09T17:54:00Z', traffic: { Requests: 8, Policies: 2 }, health: { missing: 1, partial: 2 } },
  }] });
  const [a] = data.rounds;
  assert.equal(a.score.expected, 1);
  assert.equal(a.rows[0].extra.event, undefined);
  assert.equal(a.rows[0].extra.url, 'https://example.org/venue');
  assert.deepEqual(a.rows[0].picks[0].actual.earlier, related);
  assert.equal(a.measurement.traffic.Requests, 8);
  assert.deepEqual(a.measurement.health, { missing: 1, partial: 2 });
});

test('extra reading attaches only to the reviewed occurrence and leaves the score intact', () => {
  const ref = 'night';
  const link = { label: 'Admission', address: 'https://park.example.org/fees', summary: 'Check passes.' };
  const choice = { ...first, ref };
  const rounds = [{ search: search(choice), references: [panel(choice)],
    extras: [{ h1: { optional: { ...second, ref: 'creek' } } }] }];
  const evidence = { night: [{ ...link, file: 'private-data' }], creek: [{ ...link, label: 'Fees' }] };
  const [round] = study({ evidence, rounds }).rounds;
  assert.deepEqual(round.score, study({ rounds }).rounds[0].score);
  const [row] = round.rows;
  assert.deepEqual(row.picks[0].event.reading, [link]);
  assert.equal(row.extra.event.reading[0].label, 'Fees');
  assert.equal(row.picks[0].actual.reading, undefined);
  assert.equal(row.suggestions[0].reading, undefined);
  assert.equal(row.picks[0].event.ref, undefined);
  assert.doesNotMatch(JSON.stringify(round), /private-data/);
  for (const links of [[link, link], Array(5).fill(link), [{ ...link, label: ' ' }],
    [{ ...link, summary: 'a'.repeat(301) }], [{ ...link, address: 'https://user@example.org' }],
    [{ ...link, address: 'javascript:alert(1)' }], [null], []]) {
    assert.throws(() => study({ rounds, evidence: { night: links } }), /evidence/);
  }
});

test('does not ship local paths, arbitrary fields or active content from a source', () => {
  const hostile = { ...first, title: '</script><img src=x onerror=alert(1)>', url: 'javascript:alert(2)',
    venueCalendarUrl: 'javascript:alert(3)', file: '/private/raw.html', password: 'omitted-key' };
  const data = study({ rounds: [{ search: search(hostile), references: [panel(hostile)] }] });
  const html = report(data);
  assert.doesNotMatch(html, /javascript:alert|<img src=x|omitted-key|private\/raw/);
  assert.match(html, /Content-Security-Policy/);
  assert.match(html, /default-src 'none'/);
  assert.doesNotMatch(html, /<script [^>]*src=/);
  assert.equal(JSON.parse(html.match(/<script id="study" type="application\/json">([\s\S]*?)<\/script>/)[1])
    .rounds[0].rows[0].picks[0].event.title, hostile.title);
});
