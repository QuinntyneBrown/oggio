import { execFileSync } from 'node:child_process';
import { appendFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

// A GitHub PR test merge and the final merge have different commit IDs.
// Match their two parents and tree. Only inspect metadata from the CI run.
export async function checked({ parents, tree }, repository, get) {
  if (parents.length !== 2) return null;
  const [base, head] = parents;
  const { workflow_runs: runs } = await get(
    `actions/workflows/ci.yml/runs?event=pull_request&head_sha=${head}&per_page=1`,
  );
  const run = runs[0];
  if (run?.event !== 'pull_request' || run.path !== '.github/workflows/ci.yml' ||
      run.head_repository?.full_name !== repository || run.head_sha !== head ||
      run.status !== 'completed' || run.conclusion !== 'success') return null;
  const { artifacts } = await get(`actions/runs/${run.id}/artifacts`);
  const name = `pr-main-${base}-${head}-${tree}`;
  return artifacts.some((item) => item.name === name && !item.expired) ? run.id : null;
}

async function plan() {
  const { GITHUB_OUTPUT, GITHUB_REPOSITORY, GITHUB_API_URL, GH_TOKEN } = process.env;
  const timeout = AbortSignal.timeout(15000);
  const get = async (path) => {
    const response = await fetch(`${GITHUB_API_URL}/repos/${GITHUB_REPOSITORY}/${path}`, {
      headers: { authorization: `Bearer ${GH_TOKEN}` }, signal: timeout,
    });
    if (!response.ok) throw Error(`GitHub returned ${response.status}`);
    return response.json();
  };
  const list = [];
  for (const commit of process.argv.slice(2)) {
    const [tree, ...parents] = execFileSync('git', ['show', '-s', '--format=%T %P', commit],
      { encoding: 'utf8' }).trim().split(' ');
    let run = null;
    try {
      run = await checked({ parents, tree }, GITHUB_REPOSITORY, get);
    } catch (error) {
      console.warn('Could not confirm the PR checks:', error.message);
    }
    console.log(commit, run ? `reusing successful PR checks from run ${run}` : 'running full verification');
    list.push({ commit, pr_checked: run !== null });
  }
  appendFileSync(GITHUB_OUTPUT, `list=${JSON.stringify(list)}\n`);
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) await plan();
