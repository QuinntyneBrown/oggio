// Acceptance Test
// Traces to: L2-093
// Description: Check that neither Angular app has a way to render saved text as markup: no innerHTML bindings, no sanitiser bypass and no direct HTML writes.
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { join, relative } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const root = join(fileURLToPath(import.meta.url), '../..');
const skip = new Set(['node_modules', 'dist', 'coverage', '.angular']);
function walk(dir, out = []) {
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (skip.has(entry.name)) continue;
    const path = join(dir, entry.name);
    if (entry.isDirectory()) walk(path, out);
    else if (/\.(ts|html)$/.test(entry.name) && !/\.spec\.ts$/.test(entry.name) && !path.includes('catalog')) out.push(path);
  }
  return out;
}

const forbidden = [
  [/\[innerHTML\]|\binnerHTML\s*=|\bouterHTML\s*=|insertAdjacentHTML/, 'sets HTML from a string'],
  [/\[outerHTML\]|bypassSecurityTrust\w*|DomSanitizer/, 'bypasses or reaches into the sanitiser'],
  [/document\.write\s*\(|\beval\s*\(|new Function\s*\(/, 'runs a string as markup or code'],
  [/\[(attr\.)?(srcdoc|on(click|error|load|mouse\w*|key\w*|focus|blur|submit|change|input))\]/, 'binds markup or an event handler attribute from data'],
];

test('neither Angular app renders text as markup', () => {
  const files = [...walk(join(root, 'frontend/projects'))];
  assert.ok(files.length > 100, 'the source tree was found');
  const found = [];
  for (const file of files) {
    const source = readFileSync(file, 'utf8');
    for (const [pattern, why] of forbidden) if (pattern.test(source)) found.push(`${relative(root, file)} ${why}`);
  }
  assert.deepEqual(found, []);
});

test('the check notices each pattern it forbids', () => {
  for (const sample of ['<p [innerHTML]="x"></p>', 'el.innerHTML = x', 'this.sanitizer.bypassSecurityTrustHtml(x)', 'document.write(x)', '<iframe [srcdoc]="x">'])
    assert.ok(forbidden.some(([pattern]) => pattern.test(sample)), sample);
});
