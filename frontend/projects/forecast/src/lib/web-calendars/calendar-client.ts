import type { SearchEvent } from '../search/event-index';
import { areas } from './areas';
import { openFiles } from './import-client';
import { quebecCalendar } from './quebec-calendar';
import { calgaryCalendar, edmontonCalendar } from './city-calendars';
import { calendarWindow, distinct, type CalendarPage, type CalendarWindow } from './calendar-facts';
import {
  artsCalendar,
  domains,
  ottawaCalendar,
  torontoCalendar,
  type Domain,
  type Provider,
} from './public-feeds';

export interface PublicCollection {
  area: string;
  sources: string[];
  failed: string[];
  limited: string[];
  events: SearchEvent[];
  days: 7 | 30;
  first: string;
  timeZone: string;
  asOf: string;
  received: number;
  expiresAt?: number;
  skippedFiles?: number;
  travel: string;
  travelLimit: number;
}

const sizeLimit = 4 * 1024 * 1024;
type Budget = { remaining: number };
async function readBody(response: Response, budget: Budget, csv: boolean) {
  const media = csv ? /^text\/csv(?:;|$)/i : /^application\/(?:sparql-results\+)?json(?:;|$)/i;
  if (
    response.status !== 200 ||
    response.redirected ||
    !response.body ||
    Number(response.headers.get('content-length')) > Math.min(sizeLimit, budget.remaining) ||
    /noindex/i.test(response.headers.get('x-robots-tag') ?? '') ||
    !media.test(response.headers.get('content-type') ?? '')
  ) {
    await response.body?.cancel();
    throw new Error('Calendar unavailable');
  }
  const reader = response.body.getReader();
  const decoder = new TextDecoder('utf-8', { fatal: true });
  let text = '';
  let bytes = 0;
  try {
    while (true) {
      const part = await reader.read();
      if (part.done) break;
      bytes += part.value.byteLength;
      budget.remaining -= part.value.byteLength;
      if (bytes > sizeLimit || budget.remaining < 0) throw new Error('Calendar too large');
      text += decoder.decode(part.value, { stream: true });
    }
    text += decoder.decode();
    return text;
  } finally {
    await reader.cancel();
  }
}

function waitFor(ms: number, signal: AbortSignal) {
  signal.throwIfAborted();
  if (ms <= 0) return;
  return new Promise<void>((resolve, reject) => {
    const abort = () => {
      clearTimeout(timer);
      reject(signal.reason);
    };
    const timer = setTimeout(() => {
      signal.removeEventListener('abort', abort);
      resolve();
    }, ms);
    signal.addEventListener('abort', abort, { once: true });
  });
}

export interface Progress {
  pages: number;
  result: PublicCollection;
}

// User-initiated public API reads. No arbitrary URLs, following of links,
// background polling, model-triggered requests, cookies, or search terms.
export class CalendarClient {
  private readonly available = new Map<string, number>();
  private readonly blocked = new Map<string, number>();
  private readonly cache = new Map<string, { until: number; page: CalendarPage }>();

  async cityFile(days: 7 | 30, parent: AbortSignal): Promise<PublicCollection> {
    const url = new URL('toronto-v1.json', document.baseURI);
    if (url.origin !== location.origin) throw new Error('Unexpected calendar origin');
    const signal = AbortSignal.any([parent, AbortSignal.timeout(25_000)]);
    const response = await fetch(url, {
      signal,
      credentials: 'omit',
      redirect: 'error',
      referrerPolicy: 'no-referrer',
      mode: 'same-origin',
      cache: 'no-cache',
      headers: { Accept: 'application/json' },
    });
    const toronto = await readBody(response, { remaining: sizeLimit }, false);
    return openFiles({ toronto, now: Date.now(), days }, signal);
  }

  async load(
    name: string,
    domainName: string,
    days: 7 | 30,
    now: number,
    signal: AbortSignal,
    progress?: (value: Progress) => void,
  ): Promise<PublicCollection> {
    const area = areas.find((candidate) => candidate.name === name);
    const domain = domains.find((candidate) => candidate === domainName);
    if (!area || (domainName !== 'all' && !domain)) throw new Error('Choose an area');
    const all = domainName === 'all' && area.extra === 'toronto';
    signal.throwIfAborted();
    const received = Date.now();
    const range = calendarWindow(now, days, area.zone);
    const pages: CalendarPage[] = [];
    const failed = new Set<string>();
    const limited = new Set<string>();
    const budget = { remaining: 12 * 1024 * 1024 };
    const timeout = AbortSignal.any([signal, AbortSignal.timeout(all ? 180_000 : 45_000)]);
    const collection = (inProgress = false): PublicCollection => {
      const sources = [...new Set(pages.map((p) => p.provider))];
      const incomplete = new Set(limited);
      if (inProgress) incomplete.add('Calendar search');
      for (const provider of failed) if (sources.includes(provider)) incomplete.add(provider);
      return {
        area: area.name,
        sources,
        failed: [...failed].filter((name) => !sources.includes(name)),
        limited: [...incomplete],
        events: distinct(pages.flatMap((p) => p.events)),
        days,
        first: range.first,
        timeZone: area.zone,
        asOf: new Date(now).toISOString(),
        received,
        expiresAt: Math.min(...pages.map((p) => p.expiresAt ?? Infinity)),
        travel: '',
        travelLimit: 0,
      };
    };
    const read = async (provider: Provider) => {
      try {
        const page = await this.read(provider, range, timeout, budget);
        timeout.throwIfAborted();
        // The Québec CSV is province-wide. Share the parsed facts across searches
        // while showing only the selected municipalities in each result.
        pages.push(
          provider === quebecCalendar
            ? {
                ...page,
                events: page.events.filter((item) => item.city && area.cities.includes(item.city)),
              }
            : page,
        );
        if (page.truncated && (!all || !page.next)) limited.add(page.provider);
        if (all && progress) progress({ pages: pages.length, result: collection(true) });
        return page;
      } catch {
        signal.throwIfAborted();
        failed.add(provider.name);
        return undefined;
      }
    };
    const jobs: Promise<unknown>[] = [read(artsCalendar(area))];
    if (area.extra === 'ottawa') jobs.push(read(ottawaCalendar));
    if (area.extra === 'quebec') jobs.push(read(quebecCalendar));
    if (area.extra === 'calgary') jobs.push(read(calgaryCalendar));
    if (area.extra === 'edmonton') jobs.push(read(edmontonCalendar(range)));
    if (area.extra === 'toronto') {
      const queue: { topic: Domain; cursor?: string }[] = (domain ? [domain] : domains).map(
        (topic) => ({ topic }),
      );
      // Try every category before spending any remaining requests on continuation pages.
      // Opaque cursors are encoded into the same approved path. Never follow a publisher URL.
      const visited = new Set<string>();
      const scan = async () => {
        while (queue.length && visited.size < 10 && !timeout.aborted && budget.remaining > 0) {
          const { topic, cursor } = queue.shift()!;
          const provider = torontoCalendar(area, topic, range, cursor);
          if (visited.has(provider.url)) {
            limited.add(provider.name);
            continue;
          }
          visited.add(provider.url);
          const page = await read(provider);
          if (!page) {
            if (
              (this.blocked.get(new URL(provider.url).host) ?? 0) > Date.now() ||
              !navigator.onLine
            )
              break;
            continue;
          }
          if (all && page.next) queue.push({ topic, cursor: page.next });
        }
        if (queue.length && pages.some((p) => p.provider === 'Togather')) limited.add('Togather');
      };
      jobs.push(scan());
    }
    await Promise.all(jobs);
    signal.throwIfAborted();
    if (!pages.length) throw new Error('Could not load public calendars');
    return collection();
  }

  private async read(
    provider: Provider,
    range: CalendarWindow,
    parent: AbortSignal,
    budget: Budget,
  ): Promise<CalendarPage> {
    parent.throwIfAborted();
    const key = provider.url + '|' + range.first + '|' + range.days;
    const saved = this.cache.get(key);
    if (saved && saved.until > Date.now() && (saved.page.expiresAt ?? Infinity) > range.now)
      return saved.page;
    const host = new URL(provider.url).host;
    if ((this.blocked.get(host) ?? 0) > Date.now()) throw new Error('Publisher busy');
    while ((this.available.get(host) ?? 0) > Date.now()) {
      await waitFor(this.available.get(host)! - Date.now(), parent);
    }
    parent.throwIfAborted();
    if ((this.blocked.get(host) ?? 0) > Date.now()) throw new Error('Publisher busy');
    this.available.set(host, Date.now() + 10_000);
    const signal = AbortSignal.any([parent, AbortSignal.timeout(25_000)]);
    const response = await fetch(provider.url, {
      signal,
      credentials: 'omit',
      redirect: 'error',
      referrerPolicy: 'no-referrer',
      mode: 'cors',
      cache: 'no-store',
      headers: { Accept: provider.accept },
    });
    if (response.status === 429 || response.status === 503) {
      const retry = response.headers.get('retry-after');
      const after =
        retry && /^\d+$/.test(retry) ? Date.now() + Number(retry) * 1000 : Date.parse(retry ?? '');
      this.blocked.set(host, Math.max(Date.now() + 300_000, after || 0));
    }
    const csv = provider.accept === 'text/csv';
    const text = await readBody(response, budget, csv);
    const content: unknown = csv ? text : JSON.parse(text);
    signal.throwIfAborted();
    const page = { provider: provider.name, ...provider.parse(content, range) };
    if (this.cache.size >= 12) this.cache.delete(this.cache.keys().next().value ?? '');
    this.cache.set(key, { until: Date.now() + 5 * 60_000, page });
    return page;
  }
}
