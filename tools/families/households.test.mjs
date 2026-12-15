// Unit Test: the families harness is developer tooling for household commands.
import { strict as assert } from 'node:assert';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, symlinkSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';

test('family commands still run through a linked tools directory', t => {
  const folder = mkdtempSync(join(tmpdir(), 'family-cli-'));
  t.after(() => rmSync(folder, { recursive: true, force: true }));
  const link = join(folder, 'tools');
  symlinkSync(fileURLToPath(new URL('..', import.meta.url)), link, 'junction');
  for (const command of ['browse', 'compare', 'report']) {
    const result = spawnSync(process.execPath, [join(link, 'families', command + '.mjs')], { encoding: 'utf8' });
    assert.equal(result.status, 2, command);
    assert.match(result.stderr, /Usage: node tools\/families\//);
    assert.equal(result.stdout, '');
  }
});

test('a recheck plan stays local and malformed calendar groups never trigger a refresh', () => {
  const launcher = fileURLToPath(new URL('../ingest.mjs', import.meta.url));
  for (const args of [['--recheck-plan'], ['--traffic', '--recheck-plan'],
    ['--families', 'test.tsv', '--recheck-plan', '--recheck-plan'],
    ['--source', 'ABCDEF1234,abcdef1234'], ['--source', 'ABCDEF1234,'],
    ['--source', 'abcdef1234,unknown'], ['--source', 'abcdef1234', '--source', 'fedcba1234']]) {
    const result = spawnSync(process.execPath, [launcher, ...args], { encoding: 'utf8' });
    assert.equal(result.status, 2);
    assert.match(result.stderr, /Use --(recheck-plan|source) once/);
    assert.equal(result.stdout, '');
  }
});

test('inventory needs a full family result and never starts a calendar refresh', () => {
  const launcher = fileURLToPath(new URL('../ingest.mjs', import.meta.url));
  for (const args of [['--inventory'], ['--estimate', '--inventory'],
    ['--families', 'test.tsv', '--inventory'], ['--families', 'test.tsv', '--all', '--inventory', '--inventory']]) {
    const result = spawnSync(process.execPath, [launcher, ...args], { encoding: 'utf8' });
    assert.equal(result.status, 2);
    assert.match(result.stderr, /Use --inventory once/);
    assert.equal(result.stdout, '');
  }
});

test('malformed travel filters never silently select every calendar', () => {
  const launcher = fileURLToPath(new URL('../ingest.mjs', import.meta.url));
  for (const args of [['--list', '--for-families'], ['--for-families', '--estimate'],
    ['--list', '--for-families', 'one.tsv', '--for-families', 'two.tsv'],
    ['--families', 'one.tsv', '--for-families', 'two.tsv']]) {
    const result = spawnSync(process.execPath, [launcher, ...args], { encoding: 'utf8' });
    assert.equal(result.status, 2);
    assert.match(result.stderr, /Use --for-families once/);
    assert.equal(result.stdout, '');
  }
});

test('meeting points require exactly one path and a local family selection', () => {
  const launcher = fileURLToPath(new URL('../ingest.mjs', import.meta.url));
  for (const args of [['--origins', 'place.json'], ['--estimate', '--origins', 'place.json'],
    ['--for-families', 'sample.tsv', '--origins'], ['--families', 'sample.tsv', '--origins', '--all'],
    ['--families', 'sample.tsv', '--origins', '1.json', '--origins', '2.json'],
    ['--for-families', 'sample.tsv', '--origins', '1.json', '--origins', '2.json']]) {
    const result = spawnSync(process.execPath, [launcher, ...args], { encoding: 'utf8' });
    assert.equal(result.status, 2);
    assert.match(result.stderr, /Use --origins once/);
    assert.equal(result.stdout, '');
  }
});

test('walking maps require one local file and an origin-aware search', () => {
  const launcher = fileURLToPath(new URL('../ingest.mjs', import.meta.url));
  const homes = ['--families', 'x.tsv', '--origins', 'area.json'];
  for (const args of [['--walkways', 'local'], ['--families', 'x.tsv', '--walkways', 'local'],
    ['--estimate', '--for-families', 'x.tsv', '--origins', 'area.json', '--walkways', 'local'],
    [...homes, '--walkways'], [...homes, '--walkways', '--all'],
    [...homes, '--walkways', 'one', '--walkways', 'two']]) {
    const result = spawnSync(process.execPath, [launcher, ...args], { encoding: 'utf8' });
    assert.equal(result.status, 2);
    assert.match(result.stderr, /Use --walkways once/);
    assert.equal(result.stdout, '');
  }
});

test('one hundred distinct synthetic families share an origin and have actionable preferences', () => {
  const [headers, ...lines] = readFileSync(new URL('households.tsv', import.meta.url), 'utf8')
    .trimEnd().split(/\r?\n/).map(row => row.split('\t'));
  assert.equal(lines.length, 100);
  const profiles = lines.map(row => {
    assert.equal(row.length, headers.length);
    return Object.fromEntries(headers.map((header, i) => [header, row[i]]));
  });
  for (const key of ['id', 'family', 'goal']) assert.equal(new Set(profiles.map(row => row[key])).size, 100);
  const constraints = profiles.map(({ id, family, goal, ...preferences }) => JSON.stringify(preferences));
  assert.equal(new Set(constraints).size, 100);
  for (const row of profiles) {
    assert.equal(row.home, 'L5A 4E6');
    assert.ok(Number(row.adults) > 0);
    assert.ok(row.ages.split(',').every(age => /^(?:[0-9]|1[0-7])$/.test(age)));
    assert.ok(['drive', 'walk'].includes(row.mode));
    assert.ok(Number(row.minutes) > 0 && Number(row.minutes) <= 240);
    assert.ok(row.days === '*' || row.days.split(',').every(day => /^(Mon|Tue|Wed|Thu|Fri|Sat|Sun)$/.test(day)));
    for (const value of [row.earliest, row.latest]) assert.match(value, /^(?:[01]\d|2[0-3]):[0-5]\d$/);
    assert.ok(row.earliest < row.latest);
    assert.ok(['any', 'prefer-free', 'free'].includes(row.admission));
    assert.ok(row.interests.split(',').length >= 2);
    assert.ok(!row.goal.includes('http'));
  }
});
