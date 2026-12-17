// Acceptance Test
// Traces to: L2-090, L2-181
// Description: Check that the published app's content security policy lets each site connect only to itself.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const root = join(fileURLToPath(import.meta.url), '../..');
const read = (path) => readFileSync(join(root, path), 'utf8').replace(/\r\n/g, '\n');

/** Directive name to its sources, from one policy string. */
function directives(policy) {
  return Object.fromEntries(policy.split(';').map((d) => d.trim()).filter(Boolean).map((d) => {
    const [name, ...sources] = d.split(/\s+/);
    return [name, sources];
  }));
}

const policyCs = read('backend/src/Oggio.Api/BrowserPolicy.cs');
// The policy is built from string literals: the shared directives, then each site's images.
const literals = (text) => [...text.matchAll(/"([^"\n]*)"/g)].map((m) => m[1]);
const body = policyCs.slice(policyCs.indexOf('headers.ContentSecurityPolicy ='), policyCs.indexOf('else if'));
const shared = literals(body.slice(0, body.indexOf('(admin ?'))).join('');
const [, adminImages, familyImages] = body.match(/\(admin \? "(img-src [^;"]+)"\s*:\s*"(img-src [^;"]+)"\);/);
const family = directives(shared + familyImages);
const admin = directives(shared + adminImages);

test('the family site policy never allows inline or evaluated script, other frames or other bases', () => {
  assert.deepEqual(family['default-src'], ["'self'"]);
  assert.deepEqual(family['script-src'], ["'self'"]);
  assert.deepEqual(family['worker-src'], ["'self'"]);
  assert.deepEqual(family['object-src'], ["'none'"]);
  assert.deepEqual(family['frame-ancestors'], ["'none'"]);
  assert.deepEqual(family['base-uri'], ["'self'"]);
  assert.deepEqual(family['form-action'], ["'self'"]);
  // The only wildcard is the host of a signed-in member's Google photo, and only for images (L2-181).
  const photos = 'https://*.googleusercontent.com';
  for (const [name, sources] of Object.entries(family))
    for (const s of sources) if (name !== 'img-src' || s !== photos) assert.doesNotMatch(s, /\*|unsafe-eval/);
  // The one exception: Angular components set inline styles, and styles cannot run code.
  assert.deepEqual(family['style-src'], ["'self'", "'unsafe-inline'"]);
  assert.ok(!family['script-src'].includes("'unsafe-inline'"));
});

test('each site may connect only to itself', () => {
  assert.deepEqual(family['connect-src'], ["'self'"]);
  assert.deepEqual(admin['connect-src'], ["'self'"]);
  // Fonts are bundled. Images are the page's own or inline, or a signed-in member's Google photo (L2-181).
  assert.equal(family['font-src'], undefined);
  assert.deepEqual(family['img-src'], ["'self'", 'data:', 'https://*.googleusercontent.com']);
  assert.deepEqual(admin['img-src'], ["'self'", 'data:', 'blob:']);
});

test('the shipped pages have no inline script or inline event handler', () => {
  for (const page of ['frontend/projects/oggio/src/index.html', 'frontend/projects/admin/src/index.html']) {
    const text = read(page);
    for (const script of text.matchAll(/<script\b[^>]*>/g)) assert.match(script[0], /\bsrc=/, `${page} has an inline script`);
    assert.doesNotMatch(text, /\son[a-z]+\s*=/i, `${page} has an inline event handler`);
    assert.doesNotMatch(text, /javascript:/i, page);
  }
});

test('the search worker has no network access in the published app', () => {
  assert.match(policyCs, /"default-src 'none'; script-src 'self'; connect-src 'none'"/);
  assert.match(policyCs, /StartsWith\("\/worker-"/);
});
