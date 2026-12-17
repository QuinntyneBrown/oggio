// Acceptance Test
// Traces to: L2-098, L2-107, L2-108, L2-162
// Description: Check the build budgets, lazy routes, pull request versus main workflows and coverage reports against the real configuration.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const root = join(fileURLToPath(import.meta.url), '../..');
const read = (path) => readFileSync(join(root, path), 'utf8').replace(/\r\n/g, '\n');
const angular = JSON.parse(read('frontend/angular.json'));
const workflow = (name) => read(`.github/workflows/${name}.yml`);

test('the server image carries a verified offline city database outside the browser assets', () => {
  const docker = read('Dockerfile');
  assert.match(docker, /[0-9a-f]{64} +dbip\.tgz.*sha256sum -c/);
  for (const version of [4, 6]) assert.ok(docker.includes(`dbip-city-ipv${version}.mmdb`));
  assert.match(docker, /COPY --from=cities \/cities\/ \/app\/cities\//);
  assert.match(docker, /ENV Accounts__CityDatabase=\/app\/cities/);
  assert.match(read('PRIVACY.md'), /\[DB-IP\.com\]\(https:\/\/db-ip\.com\/\)/);
});

test('every application build warns at 500 kB and fails at 1 MB, and warns at 4 kB and fails at 8 kB per stylesheet', () => {
  const apps = Object.entries(angular.projects).filter(([, project]) => project.projectType === 'application');
  assert.deepEqual(apps.map(([name]) => name).sort(), ['admin', 'oggio']);
  for (const [name, project] of apps) {
    const budgets = project.architect.build.configurations.production.budgets;
    assert.deepEqual(
      budgets.map(({ type, maximumWarning, maximumError }) => [type, maximumWarning, maximumError]),
      [['initial', '500kB', '1MB'], ['anyComponentStyle', '4kB', '8kB']],
      name,
    );
  }
});

test('the routes besides Welcome and Today load their code only when visited', () => {
  const routes = read('frontend/projects/oggio/src/app/app.routes.ts');
  const eager = [...routes.matchAll(/^import \{ (\w+) \} from '([^']+)';$/gm)].filter(([, , from]) => from === '@oggio/today' || from.startsWith('./'));
  // NotInterested is not a page. The shell already holds it, for every page's one sheet (L2-311).
  assert.match(read('frontend/projects/oggio/src/app/app.ts'), /from '\.\/not-interested\/not-interested-host'/);
  assert.deepEqual(eager.map(([, name]) => name).sort(), ['NotInterested', 'Today', 'Welcome']);
  const lazy = [...routes.matchAll(/load(?:Component|Children): \(\) => import\('([^']+)'\)/g)].map((m) => m[1]);
  // Setup's own file brings Privacy with it, so no other page downloads that dialog.
  for (const feature of ['@oggio/forecast', '@oggio/commitments', './setup-group/setup.routes', './explore/explore', './household/household'])
    assert.ok(lazy.includes(feature), `${feature} is lazy`);
  assert.doesNotMatch(routes, /import \{[^}]*\} from '@oggio\/(forecast|commitments|onboarding)'/);
});

test('a pull request runs the checks and publishes nothing; only a passing main commit publishes', () => {
  const ci = workflow('ci');
  assert.match(ci, /on:\n {2}push:\n {4}branches: \[main\]\n {2}pull_request:/);
  assert.match(ci, /verify:\n {4}if: github.event_name != 'push'/);
  assert.match(ci, /main:\n {4}needs: commits/);
  const verify = workflow('verify');
  assert.doesNotMatch(verify, /packages: write|docker push|deploy/i);
  for (const stage of ['backend', 'families', 'check', 'build', 'e2e']) assert.match(verify, new RegExp(`\\./ci ${stage}`), stage);
  const commit = workflow('commit');
  assert.match(commit, /publish:\n {4}needs: verify/);
  assert.match(commit, /if: needs\.verify\.result == 'success'\n {8}[^\n]*\n?[\s\S]*docker push/);
});

test('household journeys exercise the real API locally and in browser CI', () => {
  assert.ok(read('tools/ci.mjs').includes('e2e/live.config.ts'));
  assert.match(workflow('verify'), /\.\/ci e2e -c e2e\/live\.config\.ts/);
});

test('every pull request checks the design index against the requirements, designs and mocks', () => {
  const trace = read('tools/ci.mjs').split('async trace(log) {')[1].split('\n  },')[0];
  for (const tool of ['trace', 'tracker', 'designs-check']) assert.ok(trace.includes(`tools/${tool}.mjs`), tool);
});

test('any failing check fails the run through the single required check', () => {
  const ci = workflow('ci');
  assert.match(ci, /needs: \[verify, main\]\n {4}if: always\(\)/);
  assert.match(ci, /test "\$RESULT" = success/);
});

test('the backend builds with warnings as errors', () => {
  assert.match(read('backend/Directory.Build.props'), /<TreatWarningsAsErrors>true<\/TreatWarningsAsErrors>/);
});

test('coverage is Cobertura for Domain and Application and lcov for the frontend libraries, with no threshold', () => {
  const settings = read('backend/coverage.runsettings');
  assert.match(settings, /<Include>\[Oggio\.Domain\]\*,\[Oggio\.Application\]\*<\/Include>/);
  assert.match(settings, /<Format>cobertura<\/Format>/);
  const ci = read('tools/ci.mjs');
  assert.match(ci, /'--settings', 'coverage\.runsettings'/);
  assert.match(ci, /'--collect:XPlat Code Coverage'/);
  assert.match(ci, /\['--', '--coverage'\]/);
  for (const name of ['oggio', 'admin']) {
    const test = angular.projects[name].architect.test.options;
    // The family app covers every library; the admin app covers its own source.
    assert.deepEqual(test.coverageInclude, [name === 'oggio' ? 'projects/*/src/lib/**/*.{ts,html}' : 'projects/admin/src/**/*.ts'], name);
    assert.ok(test.coverageReporters.includes('lcovonly'), `${name} writes lcov`);
  }
  assert.doesNotMatch(settings + JSON.stringify(angular), /threshold|minimumCoverage|failBelow/i);
});

// Traces to: L2-124
test('a nightly job apart from the web application scores events, and releases move it with the rest', () => {
  const platform = read('infra/platform.bicep');
  const job = platform.slice(platform.indexOf("resource score 'Microsoft.App/jobs"), platform.indexOf("resource migrate '"));
  assert.match(job, /triggerType: 'Schedule'/);
  assert.match(job, /cronExpression: scoringCron/);
  assert.match(platform, /var scoringCron = '0 8 \* \* \*'/);
  // The discovery window of L2-100. The command stops itself at 440 seconds to shut down cleanly.
  assert.match(job, /replicaTimeout: 480\n/);
  assert.match(read('backend/src/Oggio.Discovery/ScoreCommand.cs'), /TimeSpan\.FromSeconds\(440\)/);
  assert.match(job, /args: \['\/job\/Oggio\.Discovery\.dll', '--score-events'\]/);
  const deploy = read('tools/deploy.mjs');
  assert.ok(deploy.includes('score: `${group}/jobs/score-${suffix}`'));
  assert.match(deploy, /await setImage\(jobs\.score, next\)/);
});

// Traces to: L2-318
test('the API and the jobs embed events with Azure OpenAI through their own identities, and setup fills the table once', () => {
  const platform = read('infra/platform.bicep');
  assert.match(platform, /kind: 'OpenAI'/);
  assert.match(platform, /disableLocalAuth: true/);
  assert.match(platform, /name: 'text-embedding-3-small'\n  sku: \{ name: 'GlobalStandard'/);
  // Cognitive Services OpenAI User, for the API and for the jobs.
  for (const identity of ['apiIdentity', 'jobIdentity'])
    assert.match(platform, new RegExp(`guid\\(openai\\.id, ${identity}\\.id, openAiUser\\)`), identity);
  assert.match(platform, /var openAiUser = .*'5e0bd9bd-7b93-4f28-af87-19fc36ad61bd'/);
  for (const name of ['resource api ', 'resource discovery ', 'resource score ']) {
    const block = platform.slice(platform.indexOf(name), platform.indexOf('\n}\n', platform.indexOf(name)));
    assert.match(block, /embeddings[,)]/, name);
    assert.match(block, /Embeddings__ClientId/, name);
  }
  // Two arguments, started with the job's own container so the run keeps its database settings.
  const setup = read('infra/setup.ps1');
  assert.match(setup, /Start-Job-AndWait "discover-\$suffix" 10 @\('\/job\/Oggio\.Discovery\.dll', '--embed-events'\)/);
  assert.match(setup, /\$container\.args = \$arguments/);
});

test('pull requests can smoke test the image but only main exports it', () => {
  const verify = workflow('verify');
  assert.match(verify, /if: inputs.image \|\| needs.build.outputs.image == 'true'/);
  assert.match(verify, /docker build --build-context client=client/);
  assert.match(verify, /- if: inputs.image\n +run: docker save/);
  assert.match(verify, /- if: inputs.image\n +uses: actions\/upload-artifact/);
});

test('a verified merge keeps the release build and audit, without repeating PR tests', () => {
  const ci = workflow('ci');
  const verify = workflow('verify');
  assert.match(ci, /commit: \$\{\{ fromJSON\(needs.commits.outputs.list\) \}\}/);
  assert.match(ci, /ref: \$\{\{ matrix.commit \}\}/);
  assert.doesNotMatch(ci, /pr-checks\.mjs/);
  assert.match(workflow('commit'), /image: true/);
  assert.match(verify, /pr_checks:\n    if: inputs.image/);
  assert.match(verify, /node tools\/pr-checks\.mjs "\$REF"/);
  for (const job of ['backend', 'frontend', 'e2e', 'trace', 'tool']) {
    const block = verify.split('\n  ' + job + ':\n')[1].split(/\n  \w+:/)[0];
    assert.match(block, /needs: .*pr_checks/, job);
    // A skipped main-only lookup must leave all PR tests enabled.
    assert.match(block, /if: .*?!cancelled\(\) && needs.pr_checks.outputs.checked != 'true'/, job);
  }
  assert.match(verify, /needs.build.result == 'success' && needs.build.outputs.e2e == 'true'/);
  for (const job of ['audit', 'build', 'image']) {
    const block = verify.split('\n  ' + job + ':\n')[1].split(/\n  \w+:/)[0];
    assert.doesNotMatch(block, /pr_checks/, job);
  }
});

test('reuse needs the successful CI run for this head, base and exact file tree', async () => {
  const { checked } = await import('./pr-checks.mjs');
  const repository = 'example/project';
  const base = 'a'.repeat(40), head = 'b'.repeat(40), tree = 'c'.repeat(40);
  const merge = { parents: [base, head], tree };
  const run = {
    id: 123, event: 'pull_request', status: 'completed', conclusion: 'success',
    head_sha: head, head_repository: { full_name: repository }, path: '.github/workflows/ci.yml',
  };
  const receipt = { name: `pr-main-${base}-${head}-${tree}`, expired: false };
  const lookup = (changes = {}, artifact = receipt) => async (path) => {
    if (path === 'actions/runs/123/artifacts') return { artifacts: [artifact] };
    assert.ok(path.startsWith('actions/workflows/ci.yml/runs?'));
    assert.ok(path.includes('head_sha=' + head));
    return { workflow_runs: [{ ...run, ...changes }] };
  };
  assert.equal(await checked(merge, repository, lookup()), 123);
  for (const changes of [
    { event: 'push' }, { status: 'in_progress' }, { conclusion: 'failure' },
    { conclusion: 'cancelled' }, { head_sha: base }, { path: 'other.yml' },
    { head_repository: { full_name: 'fork/project' } },
  ]) assert.equal(await checked(merge, repository, lookup(changes)), null);
  for (const change of [{ tree: head }, { parents: [tree, head] }, { parents: [base] }, { parents: [] }])
    assert.equal(await checked({ ...merge, ...change }, repository, lookup()), null);
  for (const artifact of [{ ...receipt, expired: true }, { name: 'frontend-' + tree }])
    assert.equal(await checked(merge, repository, lookup({}, artifact)), null);
  const noReceipt = async (path) => path.endsWith('/artifacts') ? { artifacts: [] } : { workflow_runs: [run] };
  assert.equal(await checked(merge, repository, noReceipt), null);
  assert.equal(await checked(merge, repository, async () => ({ workflow_runs: [] })), null);
});

test('a merge during CI waits for the same PR run while the release build proceeds', async () => {
  const { checked } = await import('./pr-checks.mjs');
  const repository = 'example/project';
  const merge = { parents: ['base', 'head'], tree: 'tree' };
  const name = 'pr-main-base-head-tree';
  const pending = {
    id: 123, event: 'pull_request', status: 'in_progress', head_sha: 'head',
    head_repository: { full_name: repository }, path: '.github/workflows/ci.yml',
  };
  const success = { ...pending, status: 'completed', conclusion: 'success' };
  const simulate = async (end, firstName = name, lastName = name, limit = 1) => {
    let waits = 0;
    const result = await checked(merge, repository, async (path) => {
      if (!path.endsWith('/artifacts')) return { workflow_runs: [waits ? end : pending] };
      assert.equal(path, 'actions/runs/123/artifacts');
      const receipt = waits ? lastName : firstName;
      return { artifacts: receipt ? [{ name: receipt, expired: false }] : [] };
    }, async () => ++waits <= limit);
    return [result, waits];
  };
  assert.deepEqual(await simulate(success), [123, 1]);
  assert.deepEqual(await simulate(success, null), [123, 1]);
  assert.deepEqual(await simulate(success, 'pr-main-other-head-tree'), [null, 0]);
  assert.deepEqual(await simulate(success, name, null), [null, 1]);
  assert.deepEqual(await simulate({ ...success, id: 456 }), [null, 1]);
  assert.deepEqual(await simulate({ ...success, conclusion: 'failure' }), [null, 1]);
  assert.deepEqual(await simulate({ ...success, conclusion: 'cancelled' }), [null, 1]);
  assert.deepEqual(await simulate(pending), [null, 2]);
});

test('both initial provisioning and subsequent API releases keep a replica running', () => {
  assert.match(read('infra/platform.bicep'), /scale: \{ minReplicas: 1, maxReplicas: 2 \}/);
  assert.match(read('tools/deploy.mjs'), /template\.scale = \{ \.\.\.template\.scale, minReplicas: 1 \}/);
});

test('production shows collections in Oggio Admin after provisioning and every API release', () => {
  assert.match(read('infra/platform.bicep'), /\{ name: 'Collections__Enabled', value: 'true' \}/);
  assert.match(read('tools/deploy.mjs'), /\{ name: 'Collections__Enabled', value: 'true' \}/);
});
