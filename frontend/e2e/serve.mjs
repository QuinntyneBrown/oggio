import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, basename } from 'node:path';
createServer(async (req, res) => {
  const url = new URL(req.url, 'http://localhost');
  const standalone = url.pathname.startsWith('/static-calendars/');
  const root = standalone ? 'dist/calendars/browser/' : 'dist/oggio/browser/';
  const path = standalone ? url.pathname.slice('/static-calendars'.length) : url.pathname;
  const ext = extname(path);
  const directory = path.match(/^\/(media\/|images\/)/)?.[1] ?? '';
  const file = ext ? directory + basename(path) : 'index.html';
  try {
    const data = await readFile(root + file);
    res.setHeader(
      'Content-Type',
      {
        '.js': 'application/javascript',
        '.css': 'text/css',
        '.woff2': 'font/woff2',
        '.svg': 'image/svg+xml',
        '.webp': 'image/webp',
      }[ext] ?? 'text/html',
    );
    res.end(data);
  } catch {
    res.writeHead(404).end();
  }
}).listen(4782, '127.0.0.1');
