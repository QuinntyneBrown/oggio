import assert from 'node:assert/strict';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { affected, fingerprint, inputs } from './checks.mjs';

const names = (...files) => affected(files).names;
const browser = ['build', 'calendars', 'e2e'];

test('selects only the checks that read a changed file', () => {
  assert.deepEqual(names('backend/src/Oggio.Domain/Ranking.cs'), ['backend']);
  assert.deepEqual(names('frontend/projects/today/src/lib/reasons.ts'), ['lint', 'unit', ...browser]);
  assert.deepEqual(names('frontend/e2e/specs/today.spec.ts'), ['lint', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Api/Admin/AdminCatalogue.cs'), ['backend', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Api/Controllers/HomePickController.cs'), ['backend', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Api/Program.cs'), ['backend', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Infrastructure/Migrations/20261215105700_Admin.cs'), ['backend', 'e2e']);
  assert.deepEqual(names('backend/src/Oggio.Discovery/calendar-https.mjs'), ['backend', 'families']);
  assert.deepEqual(names('docs/sources.md', 'README.md', 'frontend/AGENTS.md'), []);
});

test('includes files outside the app that are built into it', () => {
  assert.deepEqual(names('docs/design-system/tokens/tokens.css'), ['unit', ...browser]);
  assert.deepEqual(names('docs/design-system/tokens/contrast-pairs.json'), ['e2e']);
  for (const file of ['LICENSE', 'THIRD_PARTY_NOTICES.md', 'docs/licenses/lucide.txt', 'tools/browser-notices.mjs'])
    assert.deepEqual(names(file), browser, file);
});

test('runs everything for build scripts and unknown files', () => {
  for (const file of ['ci', 'tools/ci.mjs', '.github/workflows/ci.yml', 'new-tool/config.json']) {
    const work = affected(['docs/sources.md', file]);
    assert.equal(work.full, file);
    assert.deepEqual(work.names, Object.keys(inputs));
  }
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
