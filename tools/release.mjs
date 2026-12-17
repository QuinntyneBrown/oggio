// The release rules, separate from Azure and GitHub so that tests can replay failures.

// Azure otherwise runs the first readiness check while the server is still
// starting, then waits a full readiness interval before checking again.
export function apiProbes(probes = []) {
  const startup = { type: 'Startup', httpGet: { path: '/health', port: 8080 }, periodSeconds: 2, failureThreshold: 10 };
  return [...probes.filter((probe) => probe.type !== 'Startup'), startup];
}

// Walk forward from the live commit. Stop at unfinished checks, so commits always ship in order.
// A commit's status is 'verified' with a digest, 'failed', 'pending' or 'expired'.
export async function queue(commits, status) {
  const ready = [];
  for (const commit of commits) {
    const result = await status(commit);
    if (result.state === 'pending') return { ready, waiting: commit };
    if (result.state === 'verified') ready.push({ commit, digest: result.digest });
  }
  return { ready, waiting: null };
}

// The migration job applies the schema and refreshes the source directory, so a change to either runs it.
export const migrationInputs = [
  'backend/src/Oggio.Infrastructure/Migrations',
  'backend/src/Oggio.Infrastructure/Transfer/TransferPolicy.cs',
  // Holds the operator's own source address.
  'backend/src/Oggio.Domain/Verification.cs',
  'backend/src/Oggio.Discovery/sources.json',
  'backend/src/Oggio.Discovery/publication-grants.json',
];

// Put one image live. On failure, restore both workloads and throw.
export async function release({ commit, image }, azure, log = console.log) {
  const started = Date.now();
  const step = (name) => log(`${((Date.now() - started) / 1000).toFixed(0)} s: ${name}`);
  const before = await azure.live();
  log(`Releasing ${commit} over ${before.commit || 'the first image'}`);
  // Schema changes must also work with the previous image, so a failure here needs no undo.
  if (await azure.schemaChanged(before.commit, commit)) {
    await azure.migrate(image);
    step('migrated');
  } else step('no new migrations');
  const required = await calendar(before.origin, azure);
  const revision = await azure.create(commit, image);
  step('created ' + revision.name);
  try {
    await check(revision.origin, required, azure);
    step('new revision is healthy');
    // Wait for both updates, so that a failure never races with the restore below.
    const moved = await Promise.allSettled([azure.route(revision.name), azure.discovery(image)]);
    const stuck = moved.find((result) => result.status === 'rejected');
    if (stuck) throw stuck.reason;
    step('moved traffic and the calendar job');
    await check(before.origin, required, azure);
    step('site is healthy');
  } catch (error) {
    log(`Restoring ${before.revision}: ${error.message}`);
    const undo = await Promise.allSettled([azure.route(before.revision), azure.discovery(before.discoveryImage)]);
    const lost = undo.find((result) => result.status === 'rejected');
    if (lost) throw Error(`${error.message}. Restoring the previous release also failed: ${lost.reason.message}`);
    await azure.retire(revision.name);
    throw error;
  }
  // Keep the previous revision ready for a quick manual rollback.
  await azure.tidy([revision.name, before.revision]).catch((error) => log('Could not retire old revisions: ' + error.message));
}

// Prove recovery without a bad image. Release the live image again, then report its final check as failed.
export async function rehearse(azure, log = console.log) {
  const before = await azure.live();
  let moved = false;
  const failing = {
    ...azure,
    async route(name) {
      await azure.route(name);
      moved = name !== before.revision;
    },
    get: (url, limit) =>
      moved && url.startsWith(before.origin + '/')
        ? Promise.resolve({ status: 500, body: 'Rehearsed failure' })
        : azure.get(url, limit),
  };
  let failure;
  try {
    await release({ commit: before.commit, image: before.discoveryImage }, failing, log);
  } catch (error) {
    failure = error;
  }
  if (!failure?.message.endsWith('health status 500')) throw failure ?? Error('The rehearsed release did not fail');
  const after = await azure.live();
  if (after.revision !== before.revision || after.discoveryImage !== before.discoveryImage)
    throw Error('The rehearsal did not restore the previous release: ' + failure?.message);
  await check(after.origin, false, azure);
  log(`Restored ${after.revision} and the calendar job's image. The site is healthy.`);
}

const path = '/toronto-v1.json';
// The public lookup reads EventScores even for an unknown occurrence. It needs no
// household, creates no data and works when no publisher has a current listing.
const scorePath = '/api/scores/' + '0'.repeat(64);

async function checkScore(origin, azure) {
  const { status, body } = await azure.get(origin + scorePath, 15000);
  if (status !== 200) throw Error('event score status ' + status);
  let score;
  try { score = JSON.parse(body); }
  catch { throw Error('invalid event score response'); }
  if (score?.number !== null || score.sources !== 0 || !Array.isArray(score.factors) || score.factors.length)
    throw Error('invalid event score response');
}

// The Toronto download has a separate cache. The public area list loads the
// same PublicCalendarIndex that Today needs without creating a household.
async function checkAreas(origin, azure) {
  const { status, body } = await azure.get(origin + '/api/events/areas', 45000);
  if (status !== 200) throw Error('area list status ' + status);
  let areas;
  try { areas = JSON.parse(body); }
  catch { throw Error('invalid area list'); }
  if (!Array.isArray(areas) || areas.some((area) => !area?.key || !Number.isInteger(area.count) || area.count < 0))
    throw Error('invalid area list');
}

// An unreachable live app has no calendar to protect, and must not block its own fix.
const calendar = (origin, azure) => azure.get(origin + path).then(({ status }) => status === 200, () => false);

// A publisher outage must not block a fix, so require calendars only when the live app has them.
async function check(origin, required, azure) {
  let problem;
  for (let attempt = 0; attempt < 45; attempt++) {
    try {
      // A request sent before Azure routes to a new revision can hang, so give up quickly and try again.
      const health = await azure.get(origin + '/health', 4000);
      if (health.status === 200 && health.body === 'Healthy') {
        const { status } = await azure.get(origin + path);
        if (status === 200 || (status === 503 && !required)) {
          await checkScore(origin, azure);
          await checkAreas(origin, azure);
          return;
        }
        problem = 'calendar status ' + status;
      } else problem = 'health status ' + health.status;
    } catch (error) {
      problem = error.message;
    }
    await azure.wait(1000);
  }
  throw Error(`${origin} is not ready: ${problem}`);
}
