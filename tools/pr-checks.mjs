import { execFileSync } from 'node:child_process';
import { appendFileSync } from 'node:fs';
import { setTimeout as sleep } from 'node:timers/promises';
import { pathToFileURL } from 'node:url';

// A GitHub PR test merge and its final merge have different commit IDs.
// Match both parents and the entire tree using metadata only.
export async function checked({ parents, tree }, repository, get, wait = async () => false) {
  if (parents.length !== 2) return null;
  const [base, head] = parents;
  const name = `pr-main-${base}-${head}-${tree}`;
  let id;
  for (;;) {
    const { workflow_runs: runs } = await get(
      `actions/workflows/ci.yml/runs?event=pull_request&head_sha=${head}&per_page=1`,
    );
    const run = runs[0];
    if (run?.event !== 'pull_request' || run.path !== '.github/workflows/ci.yml' ||
        run.head_repository?.full_name !== repository || run.head_sha !== head ||
        !run.id || (id && run.id !== id)) return null;
    id = run.id;
    const complete = run.status === 'completed';
    if (complete ? run.conclusion !== 'success' : !['queued', 'in_progress'].includes(run.status)) return null;

    const { artifacts } = await get(`actions/runs/${id}/artifacts`);
    const receipt = artifacts.find((item) => item.name === name);
    if (receipt?.expired) return null;
    if (complete) return receipt ? id : null;
    // Trace uploads the receipt early. A different base or tree cannot be reused.
    if (!receipt && artifacts.some((item) => item.name.startsWith('pr-main-'))) return null;
    if (!await wait(id, Boolean(receipt))) return null;
  }
}

async function plan(commit) {
  const { GITHUB_OUTPUT, GITHUB_REPOSITORY, GITHUB_API_URL, GH_TOKEN } = process.env;
  const get = async (path) => {
    const response = await fetch(`${GITHUB_API_URL}/repos/${GITHUB_REPOSITORY}/${path}`, {
      headers: { authorization: `Bearer ${GH_TOKEN}` }, signal: AbortSignal.timeout(10000),
    });
    if (!response.ok) throw Error(`GitHub returned ${response.status}`);
    return response.json();
  };
  const started = Date.now();
  const wait = async (id, receipt) => {
    // Bound the wait for a missing trace separately from a confirmed matching run.
    if (Date.now() - started >= (receipt ? 600000 : 60000)) return false;
    console.log(commit, 'waiting for PR checks from run', id);
    await sleep(10000);
    return true;
  };
  const [tree, ...parents] = execFileSync('git', ['show', '-s', '--format=%T %P', commit],
    { encoding: 'utf8' }).trim().split(' ');
  let run = null;
  try {
    run = await checked({ parents, tree }, GITHUB_REPOSITORY, get, wait);
  } catch (error) {
    console.warn('Could not confirm the PR checks:', error.message);
  }
  console.log(commit, run ? `reusing successful PR checks from run ${run}` : 'running full verification');
  appendFileSync(GITHUB_OUTPUT, `checked=${run !== null}\n`);
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) await plan(process.argv[2]);
