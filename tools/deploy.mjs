import { execFileSync } from 'node:child_process';
import { appendFileSync } from 'node:fs';
import { apiProbes, migrationInputs, queue, rehearse, release } from './release.mjs';

const need = (name) => process.env[name] || (() => { throw Error('Missing ' + name); })();
const repository = need('GITHUB_REPOSITORY');
const image = (digest) => `ghcr.io/${repository.toLowerCase()}@${digest}`;
const group = `/subscriptions/${need('AZURE_SUBSCRIPTION_ID')}/resourceGroups/${need('AZURE_RESOURCE_GROUP')}/providers/Microsoft.App`;
const suffix = need('OGGIO_SUFFIX');
const app = `${group}/containerApps/oggio-${suffix}`;
const jobs = { migrate: `${group}/jobs/migrate-${suffix}`, discover: `${group}/jobs/discover-${suffix}`, score: `${group}/jobs/score-${suffix}` };
const wait = (ms) => new Promise((done) => setTimeout(done, ms));
const git = (...args) => execFileSync('git', args, { encoding: 'utf8' }).trim();
const token = execFileSync('az', ['account', 'get-access-token', '--query', 'accessToken', '-o', 'tsv'], { encoding: 'utf8' }).trim();

async function arm(method, path, body) {
  const response = await fetch(`https://management.azure.com${path}?api-version=2025-01-01`, {
    method, signal: AbortSignal.timeout(60000),
    headers: { authorization: 'Bearer ' + token, 'content-type': 'application/json' },
    body: body && JSON.stringify(body),
  });
  const text = await response.text();
  if (!response.ok) throw Error(`Azure ${method} ${path.split('/').slice(-2).join('/')} returned ${response.status}: ${text.slice(0, 500)}`);
  return text ? JSON.parse(text) : {};
}
async function until(what, seconds, check) {
  const end = Date.now() + seconds * 1000;
  while (Date.now() < end) {
    const result = await check();
    if (result) return result;
    await wait(2000);
  }
  throw Error(`${what} took longer than ${seconds} seconds`);
}
const settled = (path) =>
  until(path.split('/').pop() + ' update', 180, async () => {
    const item = await arm('GET', path);
    if (item.properties.provisioningState === 'Failed') throw Error(path.split('/').pop() + ' update failed');
    return item.properties.provisioningState === 'Succeeded' && item;
  });
async function setImage(path, next) {
  const { template } = (await settled(path)).properties;
  template.containers[0].image = next;
  const version = template.containers[0].env?.find((item) => item.name === 'OGGIO_COMMIT');
  if (version) version.value = next.split('@').at(-1);
  await arm('PATCH', path, { properties: { template } });
  await settled(path);
}

const azure = {
  wait,
  // The live commit's migration job already ran. An unknown commit or a Git error must run them again.
  async schemaChanged(from, to) {
    try {
      return git('diff', '--name-only', from, to, '--', ...migrationInputs) !== '';
    } catch {
      return true;
    }
  },
  async get(url, limit = 120000) {
    // A new revision starts cold and loads its events on the first request. Giving up early would restart that work.
    const response = await fetch(url, { signal: AbortSignal.timeout(limit) });
    return { status: response.status, body: await response.text() };
  },
  async live() {
    const { properties } = await settled(app);
    const { ingress } = properties.configuration;
    const route = ingress.traffic.find((item) => item.weight === 100);
    const revision = route?.revisionName ?? properties.latestReadyRevisionName;
    // Pin traffic, or Azure would send it to a new revision before it is checked.
    if (!route?.revisionName) await azure.route(revision);
    const { template } = (await arm('GET', `${app}/revisions/${revision}`)).properties;
    const discovery = await settled(jobs.discover);
    return {
      revision, origin: 'https://' + ingress.fqdn,
      commit: template.containers[0].env.find((item) => item.name === 'OGGIO_COMMIT')?.value,
      discoveryImage: discovery.properties.template.containers[0].image,
    };
  },
  async migrate(next) {
    await setImage(jobs.migrate, next);
    const { name } = await arm('POST', jobs.migrate + '/start');
    await until('Migration', 300, async () => {
      const { value } = await arm('GET', jobs.migrate + '/executions');
      const status = value.find((item) => item.name === name)?.properties.status;
      if (['Failed', 'Stopped', 'Degraded'].includes(status)) throw Error('Migration ' + status.toLowerCase());
      return status === 'Succeeded';
    });
  },
  async create(commit, next) {
    const { template } = (await settled(app)).properties;
    // A retry needs a new name even for the same commit.
    template.revisionSuffix = `c${commit.slice(0, 10)}-${Date.now().toString(36)}`;
    // Existing apps can still have the old zero minimum until their first release.
    template.scale = { ...template.scale, minReplicas: 1 };
    const [container] = template.containers;
    container.image = next;
    container.probes = apiProbes(container.probes);
    // Releases copy the live settings, so a setting the template gained reaches existing apps here.
    const released = ['OGGIO_COMMIT', 'Collections__Enabled'];
    container.env = [
      ...container.env.filter((item) => !released.includes(item.name)),
      { name: 'OGGIO_COMMIT', value: commit },
      { name: 'Collections__Enabled', value: 'true' },
    ];
    await arm('PATCH', app, { properties: { template } });
    const name = `oggio-${suffix}--${template.revisionSuffix}`;
    await settled(app);
    const { properties } = await arm('GET', `${app}/revisions/${name}`);
    return { name, origin: 'https://' + properties.fqdn, minReplicas: properties.template.scale?.minReplicas };
  },
  async route(revisionName) {
    const { ingress } = (await settled(app)).properties.configuration;
    await arm('PATCH', app, { properties: { configuration: { ingress: { ...ingress, traffic: [{ revisionName, weight: 100 }] } } } });
    await settled(app);
  },
  // The score job runs the same image. It exists only where scoring is configured.
  async discovery(next) {
    await setImage(jobs.discover, next);
    try {
      await arm('GET', jobs.score);
    } catch (error) {
      if (error.message.includes('returned 404')) return;
      throw error;
    }
    await setImage(jobs.score, next);
  },
  retire: (name) => arm('POST', `${app}/revisions/${name}/deactivate`),
  async tidy(keep) {
    const { value } = await arm('GET', app + '/revisions');
    for (const { name, properties } of value) if (properties.active && !keep.includes(name)) await azure.retire(name);
  },
};

async function github(path, body) {
  const response = await fetch(`https://api.github.com/repos/${repository}/${path}`, {
    method: body ? 'POST' : 'GET', signal: AbortSignal.timeout(30000),
    headers: { authorization: 'Bearer ' + need('GITHUB_TOKEN'), accept: 'application/vnd.github+json' },
    body: body && JSON.stringify(body),
  });
  if (!response.ok) throw Error(`GitHub ${path} returned ${response.status}`);
  return response.json();
}
async function status(commit) {
  const { statuses } = await github(`commits/${commit}/status?per_page=100`);
  const find = (name) => statuses.find((item) => item.context === name);
  if (find('release')?.state === 'failure' && process.env.RETRY !== 'true') return { state: 'failed' };
  const checks = find('verified');
  if (checks?.state === 'success' && /^sha256:[0-9a-f]{64}$/.test(checks.description))
    return { state: 'verified', digest: checks.description };
  if (checks) return { state: 'failed' };
  // A commit that asked GitHub to skip its checks would otherwise block every later release.
  const age = Date.now() - Number(git('show', '-s', '--format=%ct', commit)) * 1000;
  return { state: age > 60 * 60 * 1000 ? 'expired' : 'pending' };
}
const report = (commit, state, description) => github('statuses/' + commit, {
  state, description: description.slice(0, 140), context: 'release',
  target_url: `https://github.com/${repository}/actions/runs/${need('GITHUB_RUN_ID')}`,
});

let failed = false;
// Then release as usual, in case this run replaced a waiting one.
if (process.env.REHEARSE === 'true') {
  await rehearse(azure);
  if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, '- Rollback rehearsal passed\n');
}
const live = await azure.live();
const commits = git('rev-list', '--first-parent', '--reverse', `${live.commit}..origin/main`).split('\n').filter(Boolean);
const { ready, waiting } = await queue(commits, status);
for (const { commit, digest } of ready) {
  const started = Date.now();
  let line;
  try {
    await release({ commit, image: image(digest) }, azure);
    const pushed = Number(git('show', '-s', '--format=%ct', commit)) * 1000;
    line = `Released in ${Math.round((Date.now() - started) / 1000)} s, ${Math.round((Date.now() - pushed) / 1000)} s after the commit`;
    await report(commit, 'success', line);
  } catch (error) {
    failed = true;
    line = 'Failed: ' + error.message;
    await report(commit, 'failure', line);
  }
  console.log(commit, line);
  if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, `- \`${commit}\` ${line}\n`);
}
if (!ready.length) console.log('Nothing to release.');
if (waiting) console.log(`Waiting for checks on ${waiting}. Its own run will continue from there.`);
if (failed) process.exitCode = 1;
