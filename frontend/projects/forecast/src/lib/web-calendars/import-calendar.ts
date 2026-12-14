import type { SearchEvent } from '../search/event-index';
import type { PublicCollection } from './calendar-client';
import {
  calendarWindow,
  distinct,
  listing,
  localInstant,
  object,
  publicLink,
  type CalendarWindow,
} from './calendar-facts';

const maxBytes = 2 * 1024 * 1024;
const maxEntries = 4000;
type IcsFields = Map<string, { key: string; value: string }>;

function icsInstant(field: ReturnType<IcsFields['get']>, zone: string) {
  if (!field) return;
  const parts = /^(\d{4})(\d{2})(\d{2})(?:T(\d{2})(\d{2})(\d{2})(Z)?)?$/.exec(field.value);
  if (!parts) return;
  const day = parts[1] + '-' + parts[2] + '-' + parts[3];
  if (!parts[4]) return day;
  const supplied = field.key.match(/;TZID="?([^";:]+)"?/i)?.[1];
  // Do not guess a local time for an unrecognized timezone.
  if (supplied && !parts[7] && supplied !== zone) return;
  const point = day + 'T' + parts[4] + ':' + parts[5] + ':' + parts[6] + (parts[7] ?? '');
  return localInstant(point, zone) ?? undefined;
}

function ics(text: string, window: CalendarWindow) {
  if (
    !/^BEGIN:VCALENDAR\s*$/im.test(text) ||
    !/^END:VCALENDAR\s*$/im.test(text) ||
    /^METHOD:CANCEL\s*$/im.test(text)
  )
    return [];
  const events: SearchEvent[] = [];
  const cancelled = new Set<string>();
  const records: IcsFields[] = [];
  let fields: IcsFields | undefined;
  let nested = 0;
  for (const raw of text.replace(/\r?\n[ \t]/g, '').split(/\r?\n/)) {
    const line = raw.trim();
    if (line === 'BEGIN:VEVENT') {
      fields = new Map();
      nested = 0;
      continue;
    }
    if (!fields) continue;
    if (line === 'END:VEVENT') {
      const uid = fields.get('UID')?.value;
      if (uid && fields.get('STATUS')?.value.toUpperCase() === 'CANCELLED') cancelled.add(uid);
      records.push(fields);
      if (records.length > maxEntries) throw new Error('Too many events');
      fields = undefined;
      continue;
    }
    if (line.startsWith('BEGIN:')) {
      nested++;
      continue;
    }
    if (line.startsWith('END:')) {
      nested--;
      continue;
    }
    if (nested !== 0) continue;
    const separator = line.indexOf(':');
    if (separator < 1 || separator > 160) continue;
    const key = line.slice(0, separator);
    const name = key.split(';')[0].toUpperCase();
    if (
      ![
        'UID',
        'SUMMARY',
        'LOCATION',
        'URL',
        'DTSTART',
        'DTEND',
        'RRULE',
        'RDATE',
        'EXDATE',
        'RECURRENCE-ID',
        'STATUS',
        'CLASS',
      ].includes(name)
    )
      continue;
    const value = line
      .slice(separator + 1)
      .replace(/\\([nN\\,;])/g, (_, char: string) => (char.toLowerCase() === 'n' ? ' ' : char));
    fields.set(name, { key, value });
  }
  for (const item of records) {
    const read = (key: string) => item.get(key)?.value;
    if (
      cancelled.has(read('UID') ?? '') ||
      ['RRULE', 'EXDATE', 'RDATE', 'RECURRENCE-ID'].some((key) => item.has(key)) ||
      (read('STATUS') ?? 'CONFIRMED').toUpperCase() !== 'CONFIRMED' ||
      (read('CLASS') ?? 'PUBLIC').toUpperCase() !== 'PUBLIC'
    )
      continue;
    const start = icsInstant(item.get('DTSTART'), window.zone);
    const end = icsInstant(item.get('DTEND'), window.zone);
    if (!start || (item.has('DTEND') && !end)) continue;
    const event = listing(
      {
        provider: 'Calendar file',
        title: read('SUMMARY'),
        venue: read('LOCATION'),
        url: read('URL'),
        start,
        end,
        dateOnly: start.length === 10,
      },
      window,
    );
    if (event) events.push(event);
  }
  return events;
}

function many(value: unknown): unknown[] {
  return Array.isArray(value) ? value : value == null ? [] : [value];
}

function structured(data: unknown, window: CalendarWindow) {
  const events: SearchEvent[] = [];
  const stack = many(data).slice();
  let inspected = 0;
  while (stack.length) {
    if (++inspected > maxEntries * 8) throw new Error('Too many objects');
    const value = stack.pop();
    const row = object(value);
    const children = Array.isArray(value) ? value : Object.values(row);
    for (const child of children) if (child && typeof child === 'object') stack.push(child);
    const types = many(row['@type']);
    if (
      !types.some(
        (type) =>
          typeof type === 'string' && /^(?:https?:\/\/schema\.org\/)?[A-Za-z]*Event$/.test(type),
      )
    )
      continue;
    const mode = row['eventAttendanceMode'];
    if (
      mode != null &&
      !/^(?:https?:\/\/schema\.org\/)?OfflineEventAttendanceMode$/.test(String(mode))
    )
      continue;
    const status = row['eventStatus'];
    if (status != null && !/^(?:https?:\/\/schema\.org\/)?EventScheduled$/.test(String(status)))
      continue;
    const place = many(row['location'])[0];
    if (object(place)['@type'] === 'VirtualLocation') continue;
    const offers = many(row['offers']).map(object);
    if (
      offers.length &&
      offers.every((offer) =>
        /(?:SoldOut|OutOfStock|Discontinued)$/.test(String(offer['availability'])),
      )
    )
      continue;
    const offer = offers[0] ?? {};
    const amount = String(offer['price'] ?? '');
    const price =
      offers.length === 1 &&
      (offer['priceCurrency'] === 'CAD' || amount === '0') &&
      /^\d{1,5}(?:\.\d{1,2})?$/.test(amount)
        ? Number(amount)
        : null;
    const start = row['startDate'];
    const event = listing(
      {
        provider: 'Calendar file',
        title: row['name'],
        venue: typeof place === 'string' ? place : object(place)['name'],
        url: publicLink(row['url']) ?? publicLink(offer['url']) ?? row['@id'],
        start,
        end: row['endDate'],
        dateOnly: typeof start === 'string' && start.length === 10,
        price: row['isAccessibleForFree'] === true && !price ? 0 : price,
        category: row['genre'],
        ageRange: row['typicalAgeRange'],
      },
      window,
    );
    if (event) events.push(event);
    if (events.length > maxEntries) throw new Error('Too many listings');
  }
  return events;
}

// Parse only JSON text in a saved page. Never create DOM nodes, run scripts,
// resolve remote @context entries, load images or follow links.
function scripts(source: string) {
  const fragments: unknown[] = [];
  const tags = /<script\b[^>]{0,2048}>/gi;
  const endTag = /<\/script\s*>/gi;
  for (let tag = tags.exec(source); tag; tag = tags.exec(source)) {
    if (!/\btype\s*=\s*["']application\/ld\+json["']/i.test(tag[0])) continue;
    endTag.lastIndex = tags.lastIndex;
    const end = endTag.exec(source);
    if (!end) break;
    try {
      fragments.push(JSON.parse(source.slice(tags.lastIndex, end.index)));
    } catch {
      /* A malformed metadata block does not invalidate its siblings. */
    }
    tags.lastIndex = endTag.lastIndex;
    if (fragments.length > 500) throw new Error('Too many metadata blocks');
  }
  return fragments;
}

export interface ImportRequest {
  files: File[];
  zone: string;
  days: 7 | 30;
  now: number;
}

export async function readFiles(
  { files, zone, days, now }: ImportRequest,
  signal: AbortSignal,
): Promise<PublicCollection> {
  const received = Date.now();
  signal.throwIfAborted();
  if (
    !files.length ||
    files.length > 8 ||
    files.some(
      (file) =>
        !file.size || file.size > maxBytes || !/\.(ics|json|jsonld|html?)$/i.test(file.name),
    ) ||
    files.reduce((sum, file) => sum + file.size, 0) > 8 * 1024 * 1024
  )
    throw new Error('Unexpected file selection');
  const range = calendarWindow(now, days, zone);
  const rows: SearchEvent[] = [];
  let skipped = 0;
  let read = 0;
  // Read one document at a time. Neither file names nor source text are retained.
  for (const file of files) {
    signal.throwIfAborted();
    try {
      const source = await file.text();
      signal.throwIfAborted();
      const items = /\.ics$/i.test(file.name)
        ? ics(source, range)
        : structured(/\.html?$/i.test(file.name) ? scripts(source) : JSON.parse(source), range);
      read++;
      if (!items.length) skipped++;
      rows.push(...items);
    } catch {
      signal.throwIfAborted();
      skipped++;
    }
    if (rows.length > maxEntries) throw new Error('Too many listings');
  }
  if (!read) throw new Error('No readable calendar');
  return {
    area: files.length === 1 ? 'Calendar file' : 'Calendar files',
    sources: [files.length === 1 ? 'your file' : 'your files'],
    failed: [],
    limited: [],
    skippedFiles: skipped,
    events: distinct(rows),
    days,
    first: range.first,
    timeZone: zone,
    asOf: new Date(now).toISOString(),
    received,
    travel: '',
    travelLimit: 0,
  };
}
