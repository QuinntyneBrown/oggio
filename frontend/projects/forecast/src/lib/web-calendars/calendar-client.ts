import type { SearchEvent } from '../search/event-index';
import { areas } from './areas';
import { libraries, type CalendarKey } from './published-calendar';
import { openFiles, openPage } from './import-client';
import { providerFor, type CalendarSource } from './provider-page';
import { calendarWindow, eventKey, type CalendarPage, type CalendarWindow } from './calendar-facts';
import { domains, type Domain, type Provider } from './public-feeds';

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
  // A user action in this tab only. Never passed to the model or index worker.
  more?: {
    available(time: number): boolean;
    load(signal: AbortSignal): Promise<PublicCollection>;
  };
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

  async publishedFile(
    key: CalendarKey,
    days: 7 | 30,
    parent: AbortSignal,
    bundled: boolean,
    budget: Budget = { remaining: sizeLimit },
  ): Promise<PublicCollection> {
    if (key !== 'city' && !Object.hasOwn(libraries, key))
      throw new Error('Unknown public calendar');
    const url = new URL(
      key === 'city' ? 'toronto-v1.json' : 'calendars/' + key + '-v1.json',
      document.baseURI,
    );
    if (url.origin !== location.origin) throw new Error('Unexpected calendar origin');
    const signal = AbortSignal.any([parent, AbortSignal.timeout(25_000)]);
    const response = await fetch(url, {
      signal,
      credentials: 'omit',
      redirect: 'error',
      referrerPolicy: 'no-referrer',
      mode: 'same-origin',
      cache: bundled ? 'no-cache' : 'default',
      headers: { Accept: 'application/json' },
    });
    const published = await readBody(response, budget, false);
    return openFiles({ key, published, now: Date.now(), days }, signal);
  }

  async load(
    name: string,
    domainName: string,
    days: 7 | 30,
    now: number,
    signal: AbortSignal,
    progress?: (value: Progress) => void,
    files?: { bundled: boolean; keys: CalendarKey[] },
  ): Promise<PublicCollection> {
    const area = areas.find((candidate) => candidate.name === name);
    const domain = domains.find((candidate) => candidate === domainName);
    if (!area || (domainName !== 'all' && !domain)) throw new Error('Choose an area');
    const all = domainName === 'all' && area.extra === 'toronto';
    signal.throwIfAborted();
    const received = Date.now();
    const range = calendarWindow(now, days, area.zone);
    const pages: CalendarPage[] = [];
    const municipal: PublicCollection[] = [];
    // Index each page once. The municipal feed can contain thousands of sessions,
    // and progress updates should never have to normalise those titles again.
    const listings = new Map<string, SearchEvent>();
    const include = (events: SearchEvent[], primary = false) => {
      for (const item of events) {
        const key = eventKey(item);
        if (primary || !listings.has(key)) listings.set(key, item);
      }
    };
    const failed = new Set<string>();
    const limited = new Set<string>();
    let more: PublicCollection['more'];
    const budget = { remaining: 12 * 1024 * 1024 };
    const timeout = AbortSignal.any([signal, AbortSignal.timeout(all ? 180_000 : 45_000)]);
    const collection = (inProgress = false): PublicCollection => {
      const sources = [
        ...new Set([...municipal.flatMap((m) => m.sources), ...pages.map((p) => p.provider)]),
      ];
      const incomplete = new Set(limited);
      if (more) incomplete.add('Togather');
      if (inProgress) incomplete.add('Calendar search');
      for (const provider of failed) if (sources.includes(provider)) incomplete.add(provider);
      return {
        area: area.name,
        sources,
        failed: [...failed].filter((name) => !sources.includes(name)),
        limited: [...incomplete],
        events: [...listings.values()].sort((a, b) => a.start.localeCompare(b.start)),
        days,
        first: range.first,
        timeZone: area.zone,
        asOf: new Date(now).toISOString(),
        received,
        ...(!inProgress && more ? { more } : {}),
        expiresAt: Math.min(
          ...municipal.map((m) => m.expiresAt ?? Infinity),
          ...pages.map((p) => p.expiresAt ?? Infinity),
        ),
        travel: '',
        travelLimit: 0,
      };
    };
    const report = () => {
      if (all && progress)
        progress({ pages: pages.length + municipal.length, result: collection(true) });
    };
    const readLocal = async (key: CalendarKey, bundled: boolean) => {
      try {
        const snapshot = await this.publishedFile(key, days, timeout, bundled, budget);
        timeout.throwIfAborted();
        if (snapshot.first !== range.first) throw new Error('Calendar date changed');
        municipal.push(snapshot);
        include(snapshot.events, true);
        report();
      } catch {
        signal.throwIfAborted();
        failed.add(key === 'city' ? 'Toronto recreation and library' : libraries[key].provider);
      }
    };
    const read = async (source: CalendarSource) => {
      const provider = providerFor(source, range);
      try {
        const page = await this.read(source, provider, range, timeout, budget);
        timeout.throwIfAborted();
        // The Québec CSV is province-wide. Share the parsed facts across searches
        // while showing only the selected municipalities in each result.
        pages.push(page);
        include(
          source.kind === 'quebec'
            ? page.events.filter((item) => item.city && area.cities.includes(item.city))
            : page.events,
        );
        if (page.truncated && !page.next) limited.add(page.provider);
        report();
        return page;
      } catch {
        signal.throwIfAborted();
        failed.add(provider.name);
        return undefined;
      }
    };
    const jobs: Promise<unknown>[] = [read({ kind: 'arts', area })];
    if (domainName === 'all' && files) {
      for (const key of new Set(files.keys)) {
        if (key === 'city' ? all : area.libraries?.includes(key))
          jobs.push(readLocal(key, files.bundled));
      }
    }
    if (area.extra && area.extra !== 'toronto') jobs.push(read({ kind: area.extra }));
    if (area.extra === 'ottawa') jobs.push(read({ kind: 'ottRec' }));
    if (area.extra === 'toronto') {
      const queue: { topic: Domain; cursor?: string }[] = (domain ? [domain] : domains).map(
        (topic) => ({ topic }),
      );
      // Try every category before spending any remaining requests on continuation pages.
      // Opaque cursors are encoded into the same approved path. Never follow a publisher URL.
      const visited = new Set<string>();
      const peek = () => {
        while (queue.length) {
          const source = { kind: 'toronto', area, ...queue[0] } as const;
          const provider = providerFor(source, range);
          if (!visited.has(provider.url)) return { source, provider };
          limited.add(provider.name);
          queue.shift();
        }
        return undefined;
      };
      // Keep the same page queue, rate limiter and byte budget after the initial
      // check. A click consumes one cursor and never restarts another provider.
      const offerNext = () => {
        const task = peek();
        if (!task) return;
        const { source, provider } = task;
        const until = received + 20 * 60_000;
        const host = new URL(provider.url).host;
        const available = (time: number) =>
          time < until && budget.remaining > 0 && (this.blocked.get(host) ?? 0) <= time;
        if (!source.cursor || visited.size >= 30 || !available(Date.now())) {
          limited.add(provider.name);
          return;
        }
        let loading = false;
        const load = async (parent: AbortSignal) => {
          const time = Date.now();
          if (loading || more?.load !== load || !available(time))
            throw new Error('Page unavailable');
          loading = true;
          try {
            const stop = AbortSignal.any([
              parent,
              AbortSignal.timeout(Math.min(45_000, until - time)),
            ]);
            const page = await this.read(source, provider, range, stop, budget);
            stop.throwIfAborted();
            visited.add(provider.url);
            queue.shift();
            pages.push(page);
            include(page.events);
            if (page.next) queue.push({ topic: source.topic, cursor: page.next });
            else if (page.truncated) limited.add(provider.name);
            more = undefined;
            offerNext();
            return collection();
          } finally {
            loading = false;
          }
        };
        more = { load, available };
      };
      const scan = async () => {
        while (visited.size < (all ? 10 : 1) && !timeout.aborted && budget.remaining > 0) {
          const task = peek();
          if (!task) break;
          const { source, provider } = task;
          queue.shift();
          visited.add(provider.url);
          const page = await read(source);
          if (!page) {
            if (
              (this.blocked.get(new URL(provider.url).host) ?? 0) > Date.now() ||
              !navigator.onLine
            )
              break;
            continue;
          }
          if (page.next) queue.push({ topic: source.topic, cursor: page.next });
        }
        if (pages.some((p) => p.provider === 'Togather')) offerNext();
      };
      jobs.push(scan());
    }
    await Promise.all(jobs);
    signal.throwIfAborted();
    if (!municipal.length && !pages.length) throw new Error('Could not load public calendars');
    return collection();
  }

  private async read(
    source: CalendarSource,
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
    if ((this.blocked.get(host) ?? 0) > Date.now() || budget.remaining <= 0)
      throw new Error('Calendar unavailable');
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
    const page = await openPage({ source, range, text }, signal);
    signal.throwIfAborted();
    if (this.cache.size >= 12) this.cache.delete(this.cache.keys().next().value ?? '');
    this.cache.set(key, { until: Date.now() + 5 * 60_000, page });
    return page;
  }
}
