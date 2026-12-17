// Acceptance Test
// Traces to: L2-253, L2-255, L2-257, L2-258, L2-259, L2-260, L2-263, L2-346
// Description: Pack og, install it as a .NET tool outside the checkout and run the installed command.
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { createHash, randomUUID } from 'node:crypto';
import { mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { deflateSync } from 'node:zlib';
import { join, resolve } from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import { after, before, test } from 'node:test';

const root = resolve(import.meta.dirname, '..');
const scratch = mkdtempSync(join(tmpdir(), 'og-tool-'));
const feed = join(scratch, 'feed');
const tools = join(scratch, 'tools');
const og = join(tools, process.platform === 'win32' ? 'og.exe' : 'og');
// A private package cache keeps an earlier build with the same version out of this one.
const env = { ...process.env, DOTNET_CLI_TELEMETRY_OPTOUT: '1' };
if (process.platform === 'darwin' && !env.DOTNET_ROOT)
  env.DOTNET_ROOT = execFileSync('/bin/bash', ['tools/og-runtime.sh'], { cwd: root, encoding: 'utf8' }).trim();
const dotnet = (args, extra = {}) => execFileSync('dotnet', args, { cwd: root, encoding: 'utf8', env: { ...env, ...extra } });
const installed = (...args) => execFileSync(og, args, { cwd: scratch, encoding: 'utf8', env });

before(() => {
  dotnet(['pack', 'backend/src/Oggio.Cli', '-c', 'Release', '-o', feed, '-p:RestoreLockedMode=true']);
  const config = join(scratch, 'nuget.config');
  writeFileSync(config, `<configuration><packageSources><clear /><add key="og" value="${feed}" /></packageSources></configuration>`);
  dotnet(['tool', 'install', 'Oggio.Cli', '--tool-path', tools, '--configfile', config], { NUGET_PACKAGES: join(scratch, 'packages') });
});
after(() => rmSync(scratch, { recursive: true, force: true }));

test('the installed command prints the package version', () => {
  const [, version] = readdirSync(feed)[0].match(/^Oggio\.Cli\.(.+)\.nupkg$/i);
  assert.equal(installed('--version').trim(), version);
});

test('the installed command explains itself without a database', () => {
  assert.match(installed('--help'), /og events import --production --input events\.json --dry-run/);
});

function createDatabase(file) {
  const database = new DatabaseSync(file);
  database.exec(`CREATE TABLE Feeds (Id TEXT PRIMARY KEY, Data TEXT, CheckedAt TEXT, Imported TEXT, Revision TEXT);
    CREATE TABLE TransferSources (Id TEXT, Url TEXT, FormerUrl TEXT, Format TEXT, Active INTEGER, Approved INTEGER, Published INTEGER, Revision TEXT);`);
  return database;
}

test('the installed command reads a local database with its own SQLite library', () => {
  const file = join(scratch, 'oggio.db');
  createDatabase(file).close();
  const output = join(scratch, 'events.json');
  execFileSync(og, ['events', 'export', '--local', '--output', output], { cwd: scratch, encoding: 'utf8', env: { ...env, LocalDatabase: file } });
  assert.equal(readFileSync(output, 'utf8'), '{"schemaVersion":1,"feeds":[]}');
});

// A plain PNG, so that the installed tool must load its own image library to encode it.
function png(width, height) {
  const crc = (bytes) => {
    let c = ~0;
    for (const byte of bytes) {
      c ^= byte;
      for (let k = 0; k < 8; k++) c = c & 1 ? (c >>> 1) ^ 0xedb88320 : c >>> 1;
    }
    return ~c >>> 0;
  };
  const chunk = (type, data) => {
    const body = Buffer.concat([Buffer.from(type), data]);
    const out = Buffer.alloc(body.length + 8);
    out.writeUInt32BE(data.length, 0);
    body.copy(out, 4);
    out.writeUInt32BE(crc(body), body.length + 4);
    return out;
  };
  const header = Buffer.alloc(13);
  header.writeUInt32BE(width, 0);
  header.writeUInt32BE(height, 4);
  header.set([8, 2, 0, 0, 0], 8);
  const row = Buffer.concat([Buffer.from([0]), Buffer.alloc(width * 3, 0x7a)]);
  const pixels = deflateSync(Buffer.concat(Array.from({ length: height }, () => row)));
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', header), chunk('IDAT', pixels), chunk('IEND', Buffer.alloc(0))]);
}

test('the installed command adds a picture with its own image library', () => {
  const file = join(scratch, 'pictures.db');
  const database = createDatabase(file);
  database.exec(`CREATE TABLE AdminDocuments (Id TEXT PRIMARY KEY, Data TEXT NOT NULL, Version TEXT NOT NULL);
    CREATE TABLE AdminPhotos (Id TEXT PRIMARY KEY, Bytes BLOB NOT NULL, ContentType TEXT NOT NULL);
    INSERT INTO AdminDocuments VALUES ('catalogue', '{}', '00000000-0000-0000-0000-000000000000');`);
  database.close();
  const picture = join(scratch, 'walk.png');
  writeFileSync(picture, png(1600, 900));
  const result = spawnSync(og, ['events', 'images', 'set', '--local', '--event', 'charlie-brown-christmas', '--file', picture,
    '--alt', 'A jazz trio on stage', '--json'], { cwd: scratch, encoding: 'utf8', env: { ...env, LocalDatabase: file } });
  assert.equal(result.status, 0, result.stderr);
  assert.equal(JSON.parse(result.stdout).counts.added, 1);
  const check = new DatabaseSync(file);
  const photo = check.prepare('SELECT ContentType, length(Bytes) AS size FROM AdminPhotos').get();
  const catalogue = JSON.parse(check.prepare("SELECT Data FROM AdminDocuments WHERE Id = 'catalogue'").get().Data);
  check.close();
  assert.equal(photo.ContentType, 'image/png');
  assert.ok(photo.size > 0);
  assert.equal(catalogue.Edits['charlie-brown-christmas'].Images.at(-1).Alt, 'A jazz trio on stage');
});

test('the installed tool exports, validates, previews, imports and replays 100,000 listings within 512 MiB', (t) => {
  const origin = join(scratch, 'origin.db');
  const destination = join(scratch, 'preview.db');
  const output = join(scratch, 'family events.json');
  const expected = new Map();
  const db = createDatabase(origin);
  const empty = createDatabase(destination);
  try {
    const approve = (database) => database.prepare("INSERT INTO TransferSources VALUES (?, ?, NULL, 'ical', 1, 1, 0, ?)");
    const sources = [approve(db), approve(empty)];
    const feed = db.prepare('INSERT INTO Feeds VALUES (?, ?, ?, NULL, ?)');
    const CheckedAt = '2025-01-01T00:00:00Z';
    db.exec('BEGIN');
    empty.exec('BEGIN');
    for (let i = 0; i < 100; i++) {
      const Source = `https://example.org/sources/${i}`;
      for (const source of sources) source.run(Source, Source, randomUUID());
      const Listings = Array.from({ length: 1000 }, (_, j) => ({
        Title: `Walk ${j}`, Start: '2025-02-01T10:00:00Z', End: '2025-02-01T11:00:00Z', Venue: 'Lake Park',
        Latitude: 43.65, Longitude: -79.38, Url: `${Source}/${j}`, Price: 0, MinAge: 4, MaxAge: 120, Interests: [], VerifiedAt: null,
      }));
      assert.ok(Listings.every((listing) => Buffer.byteLength(JSON.stringify(listing)) <= 2048));
      expected.set(Source, new Set(Listings.map((item) => item.Url)));
      feed.run(Source, JSON.stringify({ Source, CheckedAt, Tag: null, Modified: null, Listings }), CheckedAt, randomUUID());
    }
    db.exec('COMMIT');
    empty.exec('COMMIT');
  } finally {
    db.close();
    empty.close();
  }

  // Each command runs in a fresh process. The peak excludes the process that built the fixture.
  function measure(args, file) {
    const options = { cwd: scratch, encoding: 'utf8', maxBuffer: 2 ** 26 };
    const local = { ...env, LocalDatabase: file, LC_ALL: 'C' };
    if (process.platform === 'win32') {
      const script = join(root, 'tools/peak-memory.ps1');
      const wrapped = spawnSync('pwsh', ['-NoProfile', '-File', script, '-Command', og], {
        ...options, env: { ...local, OG_ARGUMENTS: JSON.stringify(args) },
      });
      if (wrapped.error) throw wrapped.error;
      assert.equal(wrapped.status, 0, wrapped.stderr);
      return JSON.parse(wrapped.stdout);
    }
    // macOS time reports the command's peak resident set in bytes.
    const mac = process.platform === 'darwin';
    const result = spawnSync(mac ? '/usr/bin/time' : og, mac ? ['-l', og, ...args] : args, { ...options, env: local });
    if (result.error) throw result.error;
    const peak = mac ? Number(result.stderr.match(/^\s*(\d+)\s+maximum resident set size$/m)?.[1]) : null;
    return { status: result.status, stdout: result.stdout, stderr: result.stderr, peak };
  }

  function run(file, label, operation, ...flags) {
    const result = measure(['events', operation, ...flags, '--json'], file);
    assert.equal(result.status, 0, result.stderr);
    if (result.peak !== null) {
      t.diagnostic(`${label} peak memory: ${(result.peak / 2 ** 20).toFixed(1)} MiB`);
      assert.ok(result.peak > 0 && result.peak < 512 * 2 ** 20, `${label} peak was ${result.peak} bytes`);
    }
    const report = JSON.parse(result.stdout);
    assert.equal(report.operation, operation);
    assert.equal(report.outcome, operation === 'validate' ? 'valid' : 'completed');
    if (operation !== 'validate') {
      assert.equal(report.target, 'local');
      assert.equal(new Set(result.stderr.match(/^source [a-f0-9]+:/gm)).size, 100);
    }
    return report.counts;
  }

  assert.deepEqual(run(origin, 'export', 'export', '--local', '--output', output), { read: 100000, written: 100000 });
  assert.deepEqual(run(destination, 'validate', 'validate', '--input', output), { read: 100000, invalid: 0 });
  const compared = (added, unchanged, committed) => ({
    read: 100000, proposed: { added, updated: 0 }, unchanged, older: 0, conflicts: 0, rejected: 0,
    committed: { added: committed, updated: 0 },
  });
  const digest = () => createHash('sha256').update(readFileSync(destination)).digest('hex');
  const before = digest();
  assert.deepEqual(run(destination, 'preview', 'import', '--local', '--dry-run', '--input', output), compared(100000, 0, 0));
  assert.equal(digest(), before);
  assert.deepEqual(run(destination, 'import', 'import', '--local', '--input', output), compared(100000, 0, 100000));

  // Verify what SQLite actually stored independently of the command's summary.
  const stored = new DatabaseSync(destination, { readOnly: true });
  try {
    const feeds = stored.prepare('SELECT Id, Imported FROM Feeds').iterate();
    for (const { Id, Imported } of feeds) {
      const listings = JSON.parse(Imported).flatMap((block) => block.Listings);
      assert.equal(listings.length, 1000);
      assert.deepEqual(new Set(listings.map((item) => item.Url)), expected.get(Id));
      expected.delete(Id);
    }
    assert.equal(expected.size, 0);
  } finally {
    stored.close();
  }

  const committed = digest();
  assert.deepEqual(run(destination, 'repeat import', 'import', '--local', '--input', output), compared(0, 100000, 0));
  assert.equal(digest(), committed);
});
