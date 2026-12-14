import { get } from 'node:https';
import { isIP } from 'node:net';
import { pathToFileURL } from 'node:url';

// Always require verified TLS 1.3. The calendar reader interprets HTTP
// statuses and policy headers. This transport never follows a link.
export async function read(request, send = get) {
  const { url, agent, accept, tag, modified, limit } = request;
  const target = new URL(url);
  if (target.protocol !== 'https:' || target.username || target.password || target.port || target.hash
    || isIP(target.hostname) || !target.hostname.includes('.') || !agent || !Number.isInteger(limit)
    || limit < 1 || limit > 4 * 1024 * 1024) throw Error('Invalid calendar request');
  const headers = { 'User-Agent': agent, 'Accept-Encoding': 'identity' };
  if (accept) headers.Accept = accept;
  if (tag) headers['If-None-Match'] = tag;
  if (modified) headers['If-Modified-Since'] = modified;
  const response = await new Promise((resolve, reject) => {
    send(target, { headers, agent: false, minVersion: 'TLSv1.3', rejectUnauthorized: true,
      signal: AbortSignal.timeout(29_000) }, resolve).once('error', reject);
  });
  const h = response.headers;
  const chunks = [];
  let size = 0;
  if (response.statusCode === 200) {
    if (h['content-encoding'] && h['content-encoding'] !== 'identity') {
      response.destroy();
      throw Error('Unexpected content encoding');
    }
    for await (const chunk of response) {
      size += chunk.length;
      if (size > limit) throw Error('Calendar exceeds response limit');
      chunks.push(chunk);
    }
    if (!response.complete) throw Error('Incomplete calendar');
  } else response.destroy();
  return { Status: response.statusCode, Body: Buffer.concat(chunks).toString('base64'),
    ContentType: h['content-type'], Robots: h['x-robots-tag'], Tag: h.etag, Modified: h['last-modified'] };
}

if (process.argv[1] && pathToFileURL(process.argv[1]).href === import.meta.url) {
  try {
    let input = '';
    for await (const chunk of process.stdin.setEncoding('utf8')) input += chunk;
    process.stdout.write(JSON.stringify(await read(JSON.parse(input))));
  } catch {
    process.exitCode = 1;
  }
}
