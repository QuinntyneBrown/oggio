// Acceptance Test
// Traces to: L2-107
// Description: Release passing main commits in order, skip failed ones and restore the previous image when a revision is unhealthy.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { existsSync } from 'node:fs';
import { migrationInputs, queue, rehearse, release } from './release.mjs';

const statuses = (map) => async (commit) => map[commit] ?? { state: 'pending' };
const passed = { state: 'verified', digest: 'sha256:1' };

test('ships commits in order, skips failures and never passes an unfinished commit', async () => {
  const commits = ['a', 'b', 'c', 'd'];
  const ready = async (map) => {
    const result = await queue(commits, statuses(map));
    return [result.ready.map((item) => item.commit).join(''), result.waiting];
  };
  assert.deepEqual(await ready({ a: passed, b: { state: 'failed' }, c: passed, d: passed }), ['acd', null]);
  assert.deepEqual(await ready({ a: passed, c: passed, d: passed }), ['a', 'b']);
  assert.deepEqual(await ready({ a: { state: 'expired' }, b: passed }), ['b', 'c']);
});

const unscored = { status: 200, body: '{"number":null,"sources":0,"factors":[]}' };
const listed = { status: 200, body: '[{"key":"greater-toronto","name":"Greater Toronto","count":4}]' };
const none = { status: 200, body: '[]' };

// Records every change, with responses chosen by each test.
function cloud({ minReplicas = 1, schema = true, health = () => 'Healthy', score = () => unscored, areas = () => listed, fail } = {}) {
  const state = { traffic: 'old', discovery: 'image-old', actions: [] };
  const act = (name) => {
    state.actions.push(name);
    if (fail === name) throw Error(name + ' failed');
  };
  return {
    state,
    wait: async () => {},
    live: async () => ({ revision: state.traffic, origin: 'https://site', commit: 'a', discoveryImage: state.discovery }),
    schemaChanged: async () => schema,
    migrate: async () => act('migrate'),
    create: async () => (act('create'), { name: 'new', origin: 'https://new', minReplicas }),
    route: async (name) => ((state.traffic = name), act('route ' + name)),
    discovery: async (image) => ((state.discovery = image), act('discovery ' + image)),
    retire: async (name) => act('retire ' + name),
    tidy: async (keep) => { state.kept = keep; act('tidy'); },
    get: async (url) => {
      const target = url.startsWith('https://new') ? 'new' : state.traffic;
      if (url.endsWith('/api/events/areas')) return areas(target, state);
      if (url.endsWith('/api/scores/' + '0'.repeat(64))) return score(target, state);
      assert.ok(url.endsWith('/health'), url);
      const body = health(target, state);
      return { status: body ? 200 : 500, body };
    },
  };
}
const next = { commit: 'b', image: 'image-new' };
const quiet = () => {};

test('checks a revision before sending it traffic', async () => {
  const azure = cloud();
  await release(next, azure, quiet);
  assert.deepEqual(azure.state.actions, ['migrate', 'create', 'route new', 'discovery image-new', 'tidy']);
});

test('keep only the serving revision warm after both checks pass', async () => {
  const azure = cloud();
  await release(next, azure, quiet);
  assert.deepEqual(azure.state.kept, ['new']);
});

test('reject a revision that can sleep before it receives traffic', async () => {
  const azure = cloud({ minReplicas: 0 });
  await assert.rejects(release(next, azure, quiet), /minimum replica/);
  assert.ok(!azure.state.actions.includes('route new'));
  assert.equal(azure.state.actions.at(-1), 'retire new');
  assert.equal(azure.state.traffic, 'old');
});

test('missing EventScores access blocks traffic even with healthy events and liveness', async () => {
  for (const failure of [{ status: 500 }, { status: 200, body: '<html>Oggio</html>' }, { status: 200, body: '{}' }]) {
    const azure = cloud({ score: () => failure });
    await assert.rejects(release(next, azure, quiet), /event score/);
    assert.ok(!azure.state.actions.includes('route new'));
    assert.ok(!azure.state.actions.includes('discovery image-new'));
  }
});

test('a failed score read on the live site restores both workloads', async () => {
  const azure = cloud({ score: (_, state) => state.traffic === 'new' ? { status: 500 } : unscored });
  await assert.rejects(release(next, azure, quiet), /event score.*500/);
  assert.ok(azure.state.actions.includes('route new'));
  assert.equal(azure.state.traffic, 'old');
  assert.equal(azure.state.discovery, 'image-old');
});

test('an unhealthy revision leaves or returns both workloads to the previous image', async () => {
  for (const options of [
    { health: (target) => target !== 'new' && 'Healthy' },
    { health: (target, state) => state.traffic !== 'new' && 'Healthy' },
    { areas: (target) => (target === 'new' ? none : listed) },
    { areas: (target, state) => (state.traffic === 'new' ? none : listed) },
    { fail: 'discovery image-new' },
  ]) {
    const azure = cloud(options);
    await assert.rejects(release(next, azure, quiet));
    assert.equal(azure.state.traffic, 'old');
    assert.equal(azure.state.discovery, 'image-old');
    assert.equal(azure.state.actions.at(-1), 'retire new');
  }
});

test('runs the migration job for every input of the source directory', () => {
  for (const input of migrationInputs) assert.ok(existsSync(new URL('../' + input, import.meta.url)), input);
  for (const name of ['TransferPolicy.cs', 'sources.json', 'publication-grants.json'])
    assert.ok(migrationInputs.some((input) => input.endsWith(name)), name);
});

test('skips the migration job when the schema is unchanged', async () => {
  const azure = cloud({ schema: false });
  await release(next, azure, quiet);
  assert.deepEqual(azure.state.actions, ['create', 'route new', 'discovery image-new', 'tidy']);
});

test('a failed migration changes neither workload', async () => {
  const azure = cloud({ fail: 'migrate' });
  await assert.rejects(release(next, azure, quiet));
  assert.deepEqual(azure.state.actions, ['migrate']);
});

test('a live site with no events, or none it can serve, does not block its fix', async () => {
  for (const live of [none, { status: 500 }]) {
    const azure = cloud({ areas: (target) => (target === 'new' ? none : live) });
    await release(next, azure, quiet);
    assert.equal(azure.state.traffic, 'new');
  }
});

test('a rehearsal moves traffic, fails on purpose and restores both workloads', async () => {
  const azure = cloud({ schema: false });
  await rehearse(azure, quiet);
  assert.deepEqual(azure.state.actions,
    ['create', 'route new', 'discovery image-old', 'route old', 'discovery image-old', 'retire new']);
});

test('a rehearsal fails when it cannot reach or restore the release', async () => {
  await assert.rejects(rehearse(cloud({ schema: false, fail: 'create' }), quiet), /create failed/);
  await assert.rejects(rehearse(cloud({ schema: false, fail: 'route old' }), quiet), /route old failed/);
});

test('a cold API can pass startup immediately without waiting for another readiness period', async () => {
  const { apiProbes } = await import('./release.mjs');
  const readiness = { type: 'Readiness', httpGet: { path: '/health', port: 8080 }, periodSeconds: 10 };
  const liveness = { type: 'Liveness', httpGet: readiness.httpGet, periodSeconds: 30 };
  const probes = apiProbes([liveness, readiness]);
  assert.deepEqual(probes, [liveness, readiness, {
    type: 'Startup', httpGet: readiness.httpGet, periodSeconds: 2, failureThreshold: 10,
  }]);
  assert.deepEqual(apiProbes(probes), probes);
});

test('warm Today’s shared listings before changing traffic and verify them again after the switch', async () => {
  const seen = [];
  const azure = cloud({ areas: (target, state) => {
    seen.push([target, state.traffic]);
    return listed;
  } });
  await release(next, azure, quiet);
  // The live site first, to know whether the new one must have events.
  assert.deepEqual(seen, [['old', 'old'], ['new', 'old'], ['new', 'new']]);
  for (const failure of [{ status: 503 }, { status: 200, body: 'html' }, { status: 200, body: '{}' }]) {
    const broken = cloud({ areas: () => failure });
    await assert.rejects(release(next, broken, quiet), /area list/);
    assert.ok(!broken.state.actions.includes('route new'));
  }
});
