import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, basename } from 'node:path';
const root = 'dist/oggio/browser/';
createServer(async (req, res) => {
  const url = new URL(req.url, 'http://localhost');
  const ext = extname(url.pathname);
  const file = ext
    ? (url.pathname.startsWith('/media/') ? 'media/' : '') + basename(url.pathname)
    : 'index.html';
  try {
    const data = await readFile(root + file);
    res.setHeader(
      'Content-Type',
      {
        '.js': 'application/javascript',
        '.css': 'text/css',
        '.woff2': 'font/woff2',
        '.svg': 'image/svg+xml',
      }[ext] ?? 'text/html',
    );
    res.end(data);
  } catch {
    res.writeHead(404).end();
  }
}).listen(4782, '127.0.0.1');
