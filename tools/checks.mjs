import { createHash } from 'node:crypto';
import { readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';

// A trailing slash matches a directory. Other entries match one exact file.
// Local runs and GitHub Actions both use this map.
const app = [
  'frontend/',
  '!frontend/e2e/',
  '.editorconfig',
  'docs/design-system/tokens/tokens.css',
];
const legal = [
  'PRIVACY.md',
  'TERMS.md',
  'LICENSE',
  'THIRD_PARTY_NOTICES.md',
  'docs/licenses/lucide.txt',
  'docs/videos/assets/dm-sans-LICENSE.txt',
  'docs/videos/assets/fredoka-LICENSE.txt',
  'tools/browser-notices.mjs',
];
// Admin imports only the api and components libraries, and copies files from the family app's public
// folder. The family app imports every library and nothing from Admin.
const family = [...app, '!frontend/projects/admin/'];
const admin = [
  ...app,
  ...['commitments', 'forecast', 'oggio', 'onboarding', 'today'].map((name) => `!frontend/projects/${name}/`),
  'frontend/projects/oggio/public/',
];
const bundle = [...app, ...legal];
// The advisory databases change without any file here changing (L2-095). Acceptance traceability
// reads specs and tests from every suite, so it runs on spec-only and test-only changes too (L2-106).
// Both are cheap, run on every revision and never reuse a saved result.
export const alwaysRun = ['audit', 'trace'];
// The main journeys through both apps. ./ci runs these, and ./ci full and GitHub run every spec.
const spec = (name) => `frontend/e2e/specs/${name}.spec.ts`;
export const core = {
  family: ['setup', 'navigation', 'today', 'home', 'plans-flow', 'sign-in-return'].map(spec),
  admin: ['admin-events'].map(spec),
  // The app renders these two files as pages, and only this spec reads them.
  legal: ['legal-documents'].map(spec),
};
// What the browser specs read. They answer API calls themselves, so the backend is not an input.
export const browserInputs = [...bundle, 'frontend/e2e/'];
/** The core specs for the apps these checks rebuild, or all of them when shared test code changed. */
export function journeys(names, files) {
  const shared = files.some((file) => file.startsWith('frontend/e2e/') && !file.startsWith('frontend/e2e/specs/') && !file.startsWith('frontend/e2e/live/') && !file.endsWith('.md'));
  return [
    ...(shared || names.includes('build') ? core.family : []),
    ...(shared || names.includes('build-admin') ? core.admin : []),
    ...(files.some((file) => ['PRIVACY.md', 'TERMS.md'].includes(file)) ? core.legal : []),
  ];
}

// How many heavy checks may run together: one for every two processors and 8 GB of memory.
// Computers report slightly less memory than they have, so round it.
export const slots = (processors, bytes) =>
  Math.max(1, Math.min(Math.floor(processors / 2), Math.round(bytes / 2 ** 33)));
const imageInputs = ['Dockerfile', '.dockerignore'];
export const inputs = {
  // The backend tests hold each email to its file, and the browser checks open that file beside its mock.
  backend: ['backend/', 'global.json', '.editorconfig', 'frontend/e2e/references/emails/'],
  // dotnet pack includes all three projects referenced transitively by Oggio.Cli.
  tool: [
    'backend/src/Oggio.Cli/',
    'backend/src/Oggio.Infrastructure/',
    'backend/src/Oggio.Application/',
    'backend/src/Oggio.Domain/',
    'backend/Directory.Build.props',
    'backend/Directory.Packages.props',
    'global.json',
    '.editorconfig',
    'install-og.ps1',
    'install-og.sh',
    'tools/og-runtime.sh',
    'tools/og-tool.test.mjs',
    'tools/peak-memory.ps1',
    'tools/install-og.test.mjs',
  ],
  audit: [
    'tools/audit.mjs',
    'global.json',
    'backend/Directory.Packages.props',
    'backend/**/packages.lock.json',
    'frontend/package.json',
    'frontend/package-lock.json',
  ],
  trace: ['docs/specs/L2.md', 'docs/journeys.md', 'tools/trace.mjs', 'tools/tracker.mjs', 'backend/tests/', 'frontend/projects/', 'frontend/e2e/', 'tools/**/.test.mjs'],
  families: [
    'tools/families/',
    'tools/ingest.mjs',
    'tools/deploy.mjs',
    'tools/release.mjs',
    'tools/release.test.mjs',
    'tools/pipeline.test.mjs',
    'tools/pr-checks.mjs',
    'tools/markup.test.mjs',
    'tools/latency.test.mjs',
    'tools/csp.test.mjs',
    // These tests also check the files below, so a change to one of them runs the tests.
    'frontend/projects/',
    'frontend/angular.json',
    'backend/src/Oggio.Api/BrowserPolicy.cs',
    'backend/src/Oggio.Discovery/ScoreCommand.cs',
    'backend/src/Oggio.Discovery/source-https.mjs',
    'backend/Directory.Build.props',
    'backend/coverage.runsettings',
    'infra/platform.bicep',
    'infra/setup.ps1',
    'Dockerfile',
    'PRIVACY.md',
  ],
  lint: ['frontend/', '.editorconfig'],
  unit: family,
  // The browser and the server read a collection's rule alike, so both test the same table.
  'unit-admin': [...admin, 'backend/tests/Oggio.Tests/Fixtures/collection-rules.json'],
  build: [...family, ...legal],
  'build-admin': [...admin, ...legal],
  e2e: [
    ...bundle, 'frontend/e2e/', ...imageInputs,
    'docs/design-system/tokens/contrast-pairs.json',
    'global.json',
    'backend/Directory.Build.props',
    'backend/Directory.Packages.props',
    'backend/src/Oggio.Api/Oggio.Api.csproj',
    'backend/src/Oggio.Api/Program.cs',
    'backend/src/Oggio.Api/Accounts/',
    'backend/src/Oggio.Api/Controllers/AuthController.cs',
    'backend/src/Oggio.Api/Controllers/AccountController.cs',
    'backend/tests/Oggio.Tests/AccountSite.cs',
    'backend/src/Oggio.Api/Admin/',
    'backend/src/Oggio.Api/AdminHost.cs',
    'backend/src/Oggio.Api/Controllers/AdminAccountsController.cs',
    'backend/src/Oggio.Api/Controllers/AdminEventsController.cs',
    'backend/src/Oggio.Api/Controllers/HomePickController.cs',
    'backend/src/Oggio.Infrastructure/FamilyDb.cs',
    'backend/src/Oggio.Infrastructure/AdminDocument.cs',
    'backend/src/Oggio.Infrastructure/Migrations/',
    'backend/tests/Oggio.Tests/AdminApiTests.cs',
  ],
};

// A change to the checks themselves can affect every result.
const shared = [
  'ci',
  'ci.cmd',
  'tools/ci.mjs',
  'tools/checks.mjs',
  'tools/ci.test.mjs',
  '.github/workflows/',
  '.github/actions/',
];
// No check here reads these. Launchers have their own workflow.
const unchecked = [
  'docs/',
  'infra/',
  'tools/videos/',
  'tools/brand-pictures.mjs',
  '.agents/',
  '.claude/',
  '.codex/',
  '.github/ISSUE_TEMPLATE/',
  '.gitignore',
  'azure.yaml',
  'skills-lock.json',
  'start',
  'start.cmd',
  'stop',
  'stop.cmd',
  'ingest',
  'ingest.cmd',
  'tools/local.mjs',
  'tools/local.test.mjs',
  'tools/stop-windows.ps1',
  'tools/load.mjs',
];

export function matches(file, patterns) {
  // A trailing slash matches a directory, "**/" matches any directories between
  // a fixed prefix and suffix, and other entries match one exact file.
  const hit = (pattern) => {
    if (pattern.endsWith('/')) return file.startsWith(pattern) && !file.endsWith('.md');
    if (pattern.includes('**/')) {
      const [prefix, suffix] = pattern.split('**/');
      return file.startsWith(prefix) && file.endsWith(suffix) && file.length > prefix.length + suffix.length;
    }
    return file === pattern;
  };
  // A later, more specific entry can add back part of an excluded directory.
  return patterns.reduce(
    (found, pattern) =>
      pattern.startsWith('!') ? found && !hit(pattern.slice(1)) : found || hit(pattern),
    false,
  );
}

// Returns the affected checks and any file that forced the full suite.
export function affected(files) {
  const image = files.some((file) => imageInputs.includes(file));
  const names = new Set();
  for (const file of files) {
    const hits = Object.keys(inputs).filter((name) => matches(file, inputs[name]));
    for (const name of hits) names.add(name);
    if (hits.length) continue;
    const known = file.endsWith('.md') || matches(file, unchecked);
    if (matches(file, shared) || !known) return { names: Object.keys(inputs), full: file, image };
  }
  return { names: Object.keys(inputs).filter((name) => names.has(name) || alwaysRun.includes(name)), full: null, image };
}

// Include each path so that a rename or deletion also changes the key.
export function fingerprint(root, files, name, context, patterns = inputs[name]) {
  const hash = createHash('sha256').update(JSON.stringify([name, context]));
  for (const file of files.filter((f) => matches(f, [...patterns, ...shared])).sort()) {
    let data;
    try {
      data = readFileSync(join(root, file));
      // Direct execution on macOS also depends on the script's executable bit.
      if (file === 'install-og.sh') hash.update(String(statSync(join(root, file)).mode & 0o111));
    } catch (error) {
      if (error.code === 'ENOENT') continue; // Deleted but still in the Git index.
      throw error;
    }
    hash.update(`\0${file}\0${data.length}\0`).update(data);
  }
  return hash.digest('hex');
}
