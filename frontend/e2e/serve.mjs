import { createServer, request } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, basename } from 'node:path';
import { gzipSync } from 'node:zlib';

// Only the local integration suite routes browser calls through Kestrel.
// Preserve the challenge and cookies. Replace Google's consent screen with
// a redirect back to the real callback, using the test provider's code.
function serveApi(req, res, app, url) {
  const host = app === 'admin' ? 'admin.oggio.ca' : 'oggio.ca';
  const sent = { ...req.headers, host };
  // The API refuses a write whose Origin names another host (L2-091). Rename this server's own
  // origin along with its host, and pass any other origin on so that it is still refused.
  if (sent.origin === 'http://' + req.headers.host) sent.origin = 'https://' + host;
  const upstream = request(
    {
      hostname: '127.0.0.1',
      port: 4785,
      path: url.pathname + url.search,
      method: req.method,
      headers: sent,
    },
    (reply) => {
      const headers = reply.headers;
      if (url.pathname === '/api/admin/google' && headers.location) {
        const challenge = new URL(headers.location, 'http://localhost');
        const state = challenge.searchParams.get('state');
        if (challenge.origin !== 'https://accounts.google.com' || !state) {
          reply.resume();
          return res.writeHead(502).end();
        }
        headers.location =
          '/api/admin/google/callback?code=fake&state=' + encodeURIComponent(state);
      }
      res.writeHead(reply.statusCode, headers);
      reply.pipe(res);
    },
  );
  upstream.on('error', () => res.writeHead(502).end());
  req.pipe(upstream);
}

function serve(port, app) {
  createServer(async (req, res) => {
    const url = new URL(req.url, 'http://localhost');
    if (process.argv.includes('--admin-local') && url.pathname.startsWith('/api/')) {
      return serveApi(req, res, app, url);
    }
    const standalone = url.pathname.startsWith('/static-calendars/');
    const root = 'dist/' + (standalone ? 'calendars' : app) + '/browser/';
    const path = standalone ? url.pathname.slice('/static-calendars'.length) : url.pathname;
    if (path === '/api/home-pick/photo/original' && app === 'oggio') {
      return res.writeHead(302, { Location: '/images/charlie-brown-christmas.jpg' }).end();
    }
    const ext = extname(path);
    const directory = path.match(/^\/(media\/|images\/|gemma\/)/)?.[1] ?? '';
    const auth = !standalone && app === 'oggio' && ['/sign-in', '/sign-up'].includes(path);
    const file = ext ? directory + basename(path) : auth ? 'auth.html' : 'index.html';
    try {
      const data = await readFile(root + file);
      res.setHeader(
        'Content-Type',
        {
          '.js': 'application/javascript',
          '.wasm': 'application/wasm',
          '.css': 'text/css',
          '.woff2': 'font/woff2',
          '.svg': 'image/svg+xml',
          '.jpg': 'image/jpeg',
        }[ext] ?? 'text/html',
      );
      // The published site sends its text files compressed, so load measurements must too.
      const text = !['.woff2', '.jpg', '.png', '.webp'].includes(ext);
      if (text && req.headers['accept-encoding']?.includes('gzip')) {
        res.setHeader('Content-Encoding', 'gzip');
        return res.end(gzipSync(data));
      }
      res.end(data);
    } catch {
      res.writeHead(404).end();
    }
  }).listen(port, '127.0.0.1');
}
// The local Admin journeys choose their own ports, so they can run beside the main suite.
serve(Number(process.env.FAMILY_PORT ?? 4782), 'oggio');
serve(Number(process.env.ADMIN_PORT ?? 4783), 'admin');
