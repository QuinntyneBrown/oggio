import { strict as assert } from 'node:assert';
import { readFileSync } from 'node:fs';
import test from 'node:test';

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
