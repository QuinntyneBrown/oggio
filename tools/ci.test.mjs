// Acceptance Test
// Traces to: L2-095, L2-107
// Description: Select the affected checks, always run the dependency audit and fail on advisories or unusable reports.
import assert from 'node:assert/strict';
import { chmodSync, existsSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { npmAuditPassed, nugetFindings } from './audit.mjs';
import { affected, alwaysRun, core, fingerprint, inputs, journeys, slots } from './checks.mjs';

// The audit and the trace check run on every revision, so most cases leave them out of the comparison.
const names = (...files) => affected(files).names.filter((name) => !alwaysRun.includes(name));
const browser = ['build', 'build-admin', 'e2e'];
const units = ['unit', 'unit-admin'];

test('selects only the checks that read a changed file', () => {
  assert.deepEqual(names('backend/src/Oggio.Domain/Ranking.cs'), ['backend', 'tool']);
  assert.deepEqual(names('frontend/projects/today/src/lib/reasons.ts'), ['families', 'lint', 'unit', 'build', 'e2e']);
  assert.deepEqual(names('frontend/projects/admin/src/main.ts'), ['families', 'lint', 'unit-admin', 'build-admin', 'e2e']);
  for (const file of ['projects/components/src/lib/chip/chip.ts', 'projects/api/src/public-api.ts', 'projects/oggio/public/favicon.svg', 'angular.json'])
    assert.deepEqual(names('frontend/' + file), ['families', 'lint', ...units, ...browser], file);
  assert.deepEqual(names('frontend/e2e/specs/today.spec.ts'), ['lint', 'e2e']);
  assert.deepEqual(names('frontend/e2e/references/emails/share-email/plain.html'), ['backend', 'lint', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Api/Admin/AdminCatalogue.cs'), ['backend', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Api/Controllers/HomePickController.cs'), ['backend', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Api/Controllers/AuthController.cs'), ['backend', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Api/Accounts/DeviceCity.cs'), ['backend', 'e2e']);
  assert.deepEqual(names('backend/tests/Oggio.Tests/AccountSite.cs'), ['backend', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Api/Program.cs'), ['backend', 'e2e']);
  assert.deepEqual(names('backend/tests/Oggio.Tests/Fixtures/collection-rules.json'), ['backend', 'unit-admin']);
  assert.deepEqual(names('backend/src/Oggio.Infrastructure/Migrations/20261215105700_Admin.cs'), ['backend', 'tool', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Discovery/source-https.mjs'), ['backend', 'families']);
  assert.deepEqual(names('docs/sources.md', 'README.md', 'frontend/AGENTS.md'), []);
});

// Otherwise a pull request can break one of these rules while its own checks pass.
test('the tools tests run when a file they read changes', () => {
  for (const suite of ['pipeline', 'csp']) {
    const source = readFileSync(join(import.meta.dirname, suite + '.test.mjs'), 'utf8');
    const read = [...source.matchAll(/\bread\('([^']+)'\)/g)].map(([, file]) => file);
    assert.ok(read.length, suite);
    for (const file of read) assert.ok(affected([file]).names.includes('families'), `${suite}.test.mjs reads ${file}`);
  }
  // The markup test reads every source file of both apps.
  for (const project of ['admin', 'components', 'oggio', 'onboarding'])
    assert.ok(affected([`frontend/projects/${project}/src/a.html`]).names.includes('families'), project);
});

test('og checks include the projects and build settings packed into the installed tool', () => {
  for (const file of [
    'backend/src/Oggio.Cli/CliHost.cs',
    'backend/src/Oggio.Infrastructure/Transfer/TransferCommitter.cs',
    'backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs',
    'backend/src/Oggio.Application/Oggio.Application.csproj',
    'backend/src/Oggio.Domain/Verification.cs',
    'backend/Directory.Build.props',
    'backend/Directory.Packages.props',
  ]) {
    assert.ok(names(file).includes('tool'), file);
    const root = join(import.meta.dirname, '..');
    assert.notEqual(fingerprint(root, [file], 'tool', []), fingerprint(root, [], 'tool', []), file);
  }
});

test('removing the installer execute bit invalidates a cached tool check', { skip: process.platform === 'win32' }, () => {
  const root = mkdtempSync(join(tmpdir(), 'oggio-ci-'));
  try {
    const script = join(root, 'install-og.sh');
    writeFileSync(script, '#!/bin/bash\n', { mode: 0o755 });
    const key = () => fingerprint(root, ['install-og.sh'], 'tool', []);
    const executable = key();
    chmodSync(script, 0o644);
    assert.notEqual(key(), executable);
  } finally {
    rmSync(root, { recursive: true, force: true });
  }
});

test('includes files outside the app that are built into it', () => {
  assert.deepEqual(names('docs/design-system/tokens/tokens.css'), [...units, ...browser]);
  assert.deepEqual(names('docs/design-system/tokens/contrast-pairs.json'), ['e2e']);
  for (const file of ['TERMS.md', 'LICENSE', 'THIRD_PARTY_NOTICES.md', 'docs/licenses/lucide.txt', 'tools/browser-notices.mjs'])
    assert.deepEqual(names(file), browser, file);
  assert.deepEqual(names('PRIVACY.md'), ['families', ...browser]);
});

test('runs everything for build scripts and unknown files', () => {
  for (const file of ['ci', 'tools/ci.mjs', '.github/workflows/ci.yml', 'new-tool/config.json']) {
    const work = affected(['docs/sources.md', file]);
    assert.equal(work.full, file);
    assert.deepEqual(work.names, Object.keys(inputs));
  }
});

test('runs the audit on every revision, even when no lockfile changed', () => {
  assert.deepEqual(alwaysRun, ['audit', 'trace']);
  for (const files of [['docs/sources.md'], ['backend/src/Oggio.Domain/Ranking.cs'], ['frontend/projects/today/src/lib/reasons.ts'], []])
    assert.ok(affected(files).names.includes('audit'), files.join() || 'no files');
  // A new advisory can be published for a lockfile that has not changed.
  assert.deepEqual(affected(['docs/sources.md']).names, ['audit', 'trace']);
});

test('runs one heavy check at a time on a small computer, and more on a large one', () => {
  const gb = 2 ** 30;
  assert.equal(slots(2, 4 * gb), 1);
  assert.equal(slots(4, 8 * gb), 1);
  assert.equal(slots(4, 16 * gb), 2);
  assert.equal(slots(12, 16 * gb), 2);
  assert.equal(slots(18, 24 * gb), 3);
  // Windows reports slightly less than the installed memory.
  assert.equal(slots(8, 7.8 * gb), 1);
  assert.equal(slots(8, 15.8 * gb), 2);
});

test('the core journeys name real specs', () => {
  for (const file of Object.values(core).flat()) assert.ok(existsSync(join(import.meta.dirname, '..', file)), file);
});

test('runs the core journeys only for the app that changed', () => {
  const picked = (...files) => journeys(affected(files).names, files);
  const both = [...core.family, ...core.admin];
  assert.deepEqual(picked('frontend/projects/today/src/lib/reasons.ts'), core.family);
  assert.deepEqual(picked('frontend/projects/admin/src/main.ts'), core.admin);
  assert.deepEqual(picked('frontend/projects/components/src/lib/chip/chip.ts'), both);
  assert.deepEqual(picked('frontend/e2e/fixtures/mock-api.ts'), both);
  assert.deepEqual(picked('tools/ci.mjs'), both);
  for (const file of ['PRIVACY.md', 'TERMS.md']) assert.deepEqual(picked(file), [...both, ...core.legal], file);
  // The core specs answer API calls themselves, and an edited spec runs on its own.
  assert.deepEqual(picked('backend/src/Oggio.Api/Program.cs'), []);
  assert.deepEqual(picked('frontend/e2e/specs/choices.spec.ts'), []);
});

// The split is safe only while each app imports nothing from the other side.
test('Admin imports only the libraries its checks watch', () => {
  const sources = readdirSync(join(import.meta.dirname, '../frontend/projects/admin'), { recursive: true })
    .filter((file) => /\.(ts|scss|html)$/.test(file));
  assert.ok(sources.length > 10);
  for (const file of sources) {
    const text = readFileSync(join(import.meta.dirname, '../frontend/projects/admin', file), 'utf8');
    assert.doesNotMatch(text, /@oggio\/(?!api\b|components\b)|\.\.\/(commitments|forecast|oggio|onboarding|today)\//, file);
  }
  for (const library of ['api', 'components'])
    for (const file of readdirSync(join(import.meta.dirname, '../frontend/projects', library), { recursive: true }).filter((name) => name.endsWith('.ts')))
      assert.doesNotMatch(readFileSync(join(import.meta.dirname, '../frontend/projects', library, file), 'utf8'), /@oggio\/(?!api\b|components\b)/, file);
});

test('runs the trace check for spec-only and test-only changes', () => {
  for (const file of ['docs/specs/L2.md', 'backend/tests/Oggio.Tests/HouseholdTests.cs', 'frontend/e2e/specs/today.spec.ts', 'tools/trace.mjs'])
    assert.ok(affected([file]).names.includes('trace'), file);
  assert.deepEqual(affected(['docs/specs/L2.md']).names, ['audit', 'trace']);
});

test('still selects the audit with the build checks for either package lockfile', () => {
  const plan = (file) => affected([file]).names.filter((name) => name !== 'trace');
  assert.deepEqual(plan('backend/Directory.Packages.props'), ['backend', 'tool', 'audit', 'e2e']);
  assert.deepEqual(plan('backend/src/Oggio.Api/packages.lock.json'), ['backend', 'audit']);
  assert.deepEqual(plan('frontend/package.json'), ['audit', 'lint', ...units, ...browser]);
  assert.deepEqual(plan('frontend/package-lock.json'), ['audit', 'lint', ...units, ...browser]);
});

// L2-095: only high and critical NuGet advisories fail verification.
test('accepts a clean locked NuGet report and passes advisories below high severity', () => {
  const report = (projects) => JSON.stringify({ version: 1, parameters: '--vulnerable --include-transitive', projects });
  assert.deepEqual(nugetFindings(report([])), []);
  // Clean projects omit the empty frameworks section.
  assert.deepEqual(nugetFindings(report([{ path: 'src/Oggio.Api/Oggio.Api.csproj' }])), []);
  const below = nugetFindings(report([{
    path: 'src/Oggio.Api/Oggio.Api.csproj',
    frameworks: [{
      framework: 'net10.0',
      topLevelPackages: [{
        id: 'Example.Library', resolvedVersion: '1.0.0', transitive: false,
        vulnerabilities: [{ severity: 'Moderate', advisoryurl: 'https://github.com/advisories/GHSA-example' }],
      }],
      transitivePackages: [{
        id: 'Example.Transitive', resolvedVersion: '2.0.0', transitive: true,
        vulnerabilities: [{ severity: 'Low', advisoryurl: 'https://github.com/advisories/GHSA-transitive' }],
      }],
    }],
  }]));
  assert.deepEqual(below, []);
});

test('fails verification on high or critical NuGet advisories, direct or transitive', () => {
  const finding = nugetFindings(JSON.stringify({
    version: 1,
    projects: [{
      path: 'src/Oggio.Infrastructure/Oggio.Infrastructure.csproj',
      frameworks: [{
        framework: 'net10.0',
        topLevelPackages: [],
        transitivePackages: [{
          id: 'Example.Depth', resolvedVersion: '3.1.0', transitive: true,
          vulnerabilities: [{ severity: 'Critical', advisoryurl: 'https://github.com/advisories/GHSA-critical' }],
        }],
      }],
    }],
  }));
  assert.deepEqual(finding, [{
    project: 'src/Oggio.Infrastructure/Oggio.Infrastructure.csproj',
    id: 'Example.Depth',
    version: '3.1.0',
    transitive: true,
    severity: 'Critical',
    advisory: 'https://github.com/advisories/GHSA-critical',
  }]);
});

// Unavailable or malformed NuGet reports cannot silently pass as clean.
test('rejects an unavailable or malformed NuGet report', () => {
  for (const report of ['', 'not json', '{"projects":null}',
      JSON.stringify({ projects: [{ path: 'a/a.csproj', frameworks: [{ framework: 'net10.0', topLevelPackages: [{ id: 'X' }] }] }] })])
    assert.throws(() => nugetFindings(report), /vulnerable package report/);
});

test('passes a clean npm audit and one below the high level', () => {
  assert.equal(npmAuditPassed(JSON.stringify({ vulnerabilities: {} })), true);
  const below = npmAuditPassed(JSON.stringify({
    vulnerabilities: { example: { severity: 'moderate', effects: [], via: ['example-dep'] } },
    metadata: { vulnerabilities: { total: 1, moderate: 1 } },
  }));
  assert.equal(below, true);
});

test('fails npm audits with high or critical vulnerabilities', () => {
  const report = JSON.stringify({
    vulnerabilities: { example: { severity: 'high', via: ['example-dep'] } },
    metadata: { vulnerabilities: { total: 1, high: 1 } },
  });
  assert.equal(npmAuditPassed(report), false);
  assert.equal(npmAuditPassed(JSON.stringify({ vulnerabilities: { example: { severity: 'critical' } } })), false);
});

test('rejects an unavailable or malformed npm audit report', () => {
  for (const report of ['', 'not json', '{"vulnerabilities":null}', '[]'])
    assert.throws(() => npmAuditPassed(report), /npm audit report/);
});

test('a saved result depends on content, paths and tool versions', () => {
  const root = mkdtempSync(join(tmpdir(), 'oggio-ci-'));
  try {
    const key = (files = ['LICENSE'], version = 'v1') => fingerprint(root, files, 'build', [version]);
    writeFileSync(join(root, 'LICENSE'), 'one');
    const first = key();
    assert.equal(key(), first);
    assert.equal(key(['LICENSE', 'README.md']), first);
    assert.notEqual(key(['LICENSE'], 'v2'), first);
    writeFileSync(join(root, 'LICENSE'), 'two');
    assert.notEqual(key(), first);
    rmSync(join(root, 'LICENSE'));
    assert.notEqual(key(), first);
  } finally {
    rmSync(root, { recursive: true });
  }
});

test('image changes request the prebuilt clients for the container smoke test', () => {
  for (const file of ['Dockerfile', '.dockerignore']) {
    assert.ok(names(file).includes('e2e'));
    assert.equal(affected([file]).image, true);
  }
  assert.equal(affected(['README.md']).image, false);
});
