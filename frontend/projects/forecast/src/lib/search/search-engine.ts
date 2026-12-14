import { EventIndex, type SearchEvent, type SearchRequest, type SearchResult } from './event-index';
import type { Answer, Work } from './search.worker';

interface Pending {
  request: SearchRequest;
  resolve: (result: SearchResult) => void;
  reject: (reason: unknown) => void;
}

/** One short-lived index per displayed window. The worker has no network or storage operations. */
export class SearchEngine {
  private worker?: Worker;
  private index?: EventIndex;
  private sequence = 0;
  private readonly pending = new Map<number, Pending>();
  private closed = false;

  constructor(
    readonly events: SearchEvent[],
    readonly first: string,
    private readonly days: 7 | 30 = 30,
  ) {
    if (typeof Worker === 'undefined') return;
    try {
      const worker = new Worker(new URL('./search.worker', import.meta.url), { type: 'module' });
      this.worker = worker;
      worker.onmessage = ({ data }: MessageEvent<Answer>) => {
        this.pending.get(data.id)?.resolve(data.result);
      };
      worker.onerror = (event) => {
        event.preventDefault();
        this.fallback();
      };
      worker.onmessageerror = () => this.fallback();
      worker.postMessage({ type: 'index', events, first, days } satisfies Work);
    } catch {
      this.fallback();
    }
  }

  search(request: SearchRequest, signal: AbortSignal): Promise<SearchResult> {
    if (this.closed || signal.aborted)
      return Promise.reject(new DOMException('Closed', 'AbortError'));
    if (!this.worker) return Promise.resolve(this.local(request));
    const id = ++this.sequence;
    return new Promise((resolve, reject) => {
      const finish = () => {
        clearTimeout(timer);
        signal.removeEventListener('abort', cancel);
        this.pending.delete(id);
      };
      const cancel = () => {
        finish();
        reject(new DOMException('Cancelled', 'AbortError'));
      };
      const timer = setTimeout(() => this.fallback(), 3000);
      this.pending.set(id, {
        request,
        resolve: (result) => {
          finish();
          resolve(result);
        },
        reject: (reason) => {
          finish();
          reject(reason);
        },
      });
      signal.addEventListener('abort', cancel, { once: true });
      try {
        this.worker?.postMessage({ type: 'search', id, request } satisfies Work);
      } catch {
        this.fallback();
      }
    });
  }

  close() {
    this.closed = true;
    this.worker?.terminate();
    this.worker = undefined;
    for (const entry of this.pending.values())
      entry.reject(new DOMException('Closed', 'AbortError'));
    this.index = undefined;
  }

  private local(request: SearchRequest) {
    return (this.index ??= new EventIndex(this.events, this.first, this.days)).search(request);
  }

  private fallback() {
    this.worker?.terminate();
    this.worker = undefined;
    for (const item of this.pending.values()) item.resolve(this.local(item.request));
  }
}
