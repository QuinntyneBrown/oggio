import { readFiles, type ImportRequest } from './import-calendar';
import { readPublished, type PublishedFile } from './published-calendar';
import type { PublicCollection } from './calendar-client';
import type { CalendarPage } from './calendar-facts';
import { parsePage, type PageRequest } from './provider-page';

// A worker keeps large calendars off the UI thread and can be terminated in
// the middle of parsing. File blobs are cloned by reference by the browser.
export function openFiles(request: ImportRequest | PublishedFile, signal: AbortSignal) {
  return inWorker<PublicCollection>(request, signal, () =>
    'published' in request ? readPublished(request) : readFiles(request, signal),
  );
}

export async function openPage(request: PageRequest, signal: AbortSignal) {
  signal.throwIfAborted();
  // A small response costs less to parse directly than to start a new worker.
  if (request.text.length < 128 * 1024) return parsePage(request);
  return inWorker(request, signal, () => parsePage(request));
}

async function inWorker<T extends CalendarPage | PublicCollection>(
  request: ImportRequest | PublishedFile | PageRequest,
  signal: AbortSignal,
  fallback: () => T | Promise<T>,
): Promise<T> {
  signal.throwIfAborted();
  let worker: Worker;
  try {
    if (typeof Worker === 'undefined') throw new Error('No worker');
    worker = new Worker(new URL('./calendar.worker', import.meta.url), { type: 'module' });
  } catch {
    return fallback();
  }
  let timer: ReturnType<typeof setTimeout> | undefined;
  let abort: () => void = () => {};
  try {
    return await new Promise<T>((resolve, reject) => {
      abort = () => reject(signal.reason);
      signal.addEventListener('abort', abort, { once: true });
      const fail = () => reject(new Error('Could not read calendars'));
      timer = setTimeout(fail, 15_000);
      worker.onerror = (event) => {
        event.preventDefault();
        fail();
      };
      worker.onmessageerror = fail;
      worker.onmessage = ({ data }: MessageEvent<T | null>) => (data ? resolve(data) : fail());
      worker.postMessage(request);
    });
  } finally {
    clearTimeout(timer);
    signal.removeEventListener('abort', abort);
    worker.terminate();
  }
}
