// Unit Test: the calendar fetch helper is developer tooling for the families harness.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Readable } from 'node:stream';
import { EventEmitter } from 'node:events';
import { read } from '../../backend/src/Oggio.Discovery/calendar-https.mjs';

const request = { url: 'https://events.example.org/events', agent: 'Calendar', limit: 6, tag: '"first"' };
function fake(status, headers = {}, complete = true) {
  return function send(url, options, receive) {
    assert.equal(url.href, request.url);
    assert.equal(options.minVersion, 'TLSv1.3');
    assert.equal(options.rejectUnauthorized, true);
    assert.equal(options.headers['If-None-Match'], '"first"');
    assert.equal(options.headers['User-Agent'], request.agent);
    const stream = Readable.from([Buffer.from('abc'), Buffer.from('def')]);
    receive(Object.assign(stream, { statusCode: status, headers, complete }));
    return new EventEmitter();
  };
}

test('preserves crawler directives, content type and cache validators over modern HTTPS', async () => {
  const res = await read(request, fake(200, { 'x-robots-tag': 'noindex', 'content-type': 'text/calendar',
    etag: '"second"', 'last-modified': 'Mon, 17 Jan 2033 10:00:00 GMT' }));
  assert.equal(res.Status, 200);
  assert.equal(res.Robots, 'noindex');
  assert.equal(res.Tag, '"second"');
  assert.equal(res.ContentType, 'text/calendar');
  assert.equal(res.Modified, 'Mon, 17 Jan 2033 10:00:00 GMT');
  assert.equal(Buffer.from(res.Body, 'base64').toString(), 'abcdef');
});

test('passes through redirects and publisher errors without following them or returning a body', async () => {
  for (const status of [301, 304, 404, 429, 503]) {
    const reply = await read(request, fake(status, { location: 'https://other.example.org/' }));
    assert.equal(reply.Body, '');
    assert.equal(reply.Status, status);
  }
});

test('enforces body size, scheme, credentials and completeness', async () => {
  for (const url of ['http://example.org/', 'https://localhost/', 'https://a:pw@example.org/', 'https://127.0.0.1/'])
    await assert.rejects(read({ ...request, url }, fake(200)), /Invalid calendar request/);
  await assert.rejects(read({ ...request, limit: 5 }, fake(200)), /limit/);
  await assert.rejects(read(request, fake(200, {}, false)), /Incomplete/);
  await assert.rejects(read(request, fake(200, { 'content-encoding': 'gzip' })), /encoding/);
});
