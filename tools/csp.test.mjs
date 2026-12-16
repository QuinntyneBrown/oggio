// Acceptance Test
// Traces to: L2-090, L2-181
// Description: Check the content security policies of the published app, the Explore entry point and the static build agree with each other and with the calendar providers the browser may call.
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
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
const listed = (text) => [...text.matchAll(/https:\/\/[a-z0-9.-]+/g)].map((m) => m[0]).sort();
const calendars = policyCs.match(/Calendars =\n\s+((?:"[^"]*"\s*\+?\s*)+);/)[1];
const apiOrigins = listed(calendars);
const html = read('frontend/projects/oggio/src/calendars.html');
const staticPolicy = directives(html.match(/http-equiv="Content-Security-Policy"\s+content="([^"]+)"/)[1]);
// The policy is built from string literals: the shared directives, then the family site's images and connections.
const literals = (text) => [...text.matchAll(/"([^"\n]*)"/g)].map((m) => m[1]);
const body = policyCs.slice(policyCs.indexOf('headers.ContentSecurityPolicy ='), policyCs.indexOf('else if'));
const shared = literals(body.slice(0, body.indexOf('(admin ?'))).join('');
const familyOnly = body.match(/:\s*"(img-src [^;"]+; connect-src 'self' )"\s*\+\s*Calendars/)[1];
const family = directives(shared + familyOnly + calendars.replace(/"\s*\+\s*"/g, ''));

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

test('the page may connect only to itself and the explicitly listed calendar providers', () => {
  assert.equal(apiOrigins.length, 7);
  assert.deepEqual(family['connect-src'].slice(0, 1), ["'self'"]);
  assert.deepEqual(listed(family['connect-src'].join(' ')), apiOrigins);
  // Fonts are bundled. Images are the page's own or inline, or a signed-in member's Google photo (L2-181).
  assert.equal(family['font-src'], undefined);
  assert.deepEqual(family['img-src'], ["'self'", 'data:', 'https://*.googleusercontent.com']);
});

test('the static Explore build allows the same providers, no form posts and no other base', () => {
  assert.deepEqual(staticPolicy['default-src'], ["'self'"]);
  assert.equal(staticPolicy['script-src'], undefined); // falls back to default-src 'self'
  assert.deepEqual(staticPolicy['object-src'], ["'none'"]);
  assert.deepEqual(staticPolicy['base-uri'], ["'self'"]);
  assert.deepEqual(staticPolicy['form-action'], ["'none'"]);
  assert.deepEqual(listed(staticPolicy['connect-src'].join(' ')), apiOrigins);
  assert.deepEqual(staticPolicy['connect-src'].slice(0, 1), ["'self'"]);
  // A meta policy cannot carry frame-ancestors, so the static host must send it as a header (documented).
  assert.equal(staticPolicy['frame-ancestors'], undefined);
});

test('every allowed provider origin is one the browser code calls, and no call goes elsewhere', () => {
  const dir = join(root, 'frontend/projects/forecast/src/lib/web-calendars');
  // areas.ts holds links shown to people, not requests.
  const sources = readdirSync(dir).filter((f) => f.endsWith('.ts') && !f.endsWith('.spec.ts') && f !== 'areas.ts').map((f) => read(`frontend/projects/forecast/src/lib/web-calendars/${f}`)).join('\n');
  const called = new Set([...sources.matchAll(/['`]https:\/\/([a-z0-9.-]+)/g)].map((m) => 'https://' + m[1]));
  for (const origin of apiOrigins) assert.ok(called.has(origin), `${origin} is allowed but nothing calls it`);
  const fetched = [...sources.matchAll(/(?:url|host)(?::|\s*=)\s*['`](https:\/\/[a-z0-9.-]+)/g)].map((m) => m[1]);
  for (const origin of fetched) assert.ok(apiOrigins.includes(origin), `${origin} is called but not allowed`);
});

test('the shipped pages have no inline script or inline event handler', () => {
  for (const page of ['frontend/projects/oggio/src/index.html', 'frontend/projects/oggio/src/calendars.html', 'frontend/projects/admin/src/index.html']) {
    const text = read(page);
    for (const script of text.matchAll(/<script\b[^>]*>/g)) assert.match(script[0], /\bsrc=/, `${page} has an inline script`);
    assert.doesNotMatch(text, /\son[a-z]+\s*=/i, `${page} has an inline event handler`);
    assert.doesNotMatch(text, /javascript:/i, page);
  }
});

test('the two calendar workers keep no network access in the published app', () => {
  assert.match(policyCs, /"default-src 'none'; script-src 'self'; connect-src 'none'"/);
  assert.match(policyCs, /StartsWith\("\/worker-"/);
});
