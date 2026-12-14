import type { SearchEvent } from '../search/event-index';
import { areas } from './areas';
import { calendarWindow, distinct, type CalendarPage, type CalendarWindow } from './calendar-facts';
import {
  artsCalendar,
  domains,
  ottawaCalendar,
  torontoCalendar,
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
  travel: string;
  travelLimit: number;
}

const sizeLimit = 4 * 1024 * 1024;
async function json(response: Response) {
  if (
    !response.ok ||
    response.redirected ||
    !response.body ||
    Number(response.headers.get('content-length')) > sizeLimit ||
    /noindex/i.test(response.headers.get('x-robots-tag') ?? '') ||
    !/^application\/(?:sparql-results\+)?json(?:;|$)/i.test(
      response.headers.get('content-type') ?? '',
    )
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
      if (bytes > sizeLimit) throw new Error('Calendar too large');
      text += decoder.decode(part.value, { stream: true });
    }
    return JSON.parse(text + decoder.decode()) as unknown;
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

// One user-initiated read per selected API. No arbitrary URLs, following of links,
// background polling, model-triggered requests, cookies, or search terms.
export class CalendarClient {
  private readonly available = new Map<string, number>();
  private readonly cache = new Map<string, { until: number; page: CalendarPage }>();

  async load(
    name: string,
    domainName: string,
    days: 7 | 30,
    now: number,
    signal: AbortSignal,
  ): Promise<PublicCollection> {
    const area = areas.find((candidate) => candidate.name === name);
    const domain = domains.find((candidate) => candidate === domainName);
    if (!area || !domain) throw new Error('Choose an area');
    const received = Date.now();
    const range = calendarWindow(now, days, area.zone);
    const providers = [artsCalendar(area)];
    if (area.extra === 'ottawa') providers.push(ottawaCalendar);
    if (area.extra === 'toronto') providers.push(torontoCalendar(area, domain, range));
    const responses = await Promise.allSettled(
      providers.map((provider) => this.read(provider, range, signal)),
    );
    signal.throwIfAborted();
    const pages: CalendarPage[] = [];
    const failed: string[] = [];
    responses.forEach((response, index) => {
      if (response.status === 'fulfilled') pages.push(response.value);
      else failed.push(providers[index].name);
    });
    if (!pages.length) throw new Error('Could not load public calendars');
    return {
      area: area.name,
      sources: pages.map((p) => p.provider),
      failed,
      limited: pages.filter((p) => p.truncated).map((p) => p.provider),
      events: distinct(pages.flatMap((page) => page.events)),
      days,
      first: range.first,
      timeZone: area.zone,
      asOf: new Date(now).toISOString(),
      received,
      travel: '',
      travelLimit: 0,
    };
  }

  private async read(
    provider: Provider,
    range: CalendarWindow,
    parent: AbortSignal,
  ): Promise<CalendarPage> {
    parent.throwIfAborted();
    const key = provider.url + '|' + range.first + '|' + range.days;
    const saved = this.cache.get(key);
    if (saved && saved.until > Date.now()) return saved.page;
    const signal = AbortSignal.any([parent, AbortSignal.timeout(25_000)]);
    const host = new URL(provider.url).host;
    await waitFor((this.available.get(host) ?? 0) - Date.now(), signal);
    signal.throwIfAborted();
    this.available.set(host, Date.now() + 10_000);
    const response = await fetch(provider.url, {
      signal,
      credentials: 'omit',
      redirect: 'error',
      referrerPolicy: 'no-referrer',
      mode: 'cors',
      cache: 'no-store',
      headers: { Accept: provider.accept },
    });
    const content = await json(response);
    signal.throwIfAborted();
    const page = { provider: provider.name, ...provider.parse(content, range) };
    if (this.cache.size >= 5) this.cache.delete(this.cache.keys().next().value ?? '');
    this.cache.set(key, { until: Date.now() + 5 * 60_000, page });
    return page;
  }
}
