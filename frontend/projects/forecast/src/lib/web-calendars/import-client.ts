import { readFiles, type ImportRequest } from './import-calendar';
import { readToronto, type TorontoFile } from './toronto-file';
import type { PublicCollection } from './calendar-client';

// A worker keeps large calendars off the UI thread and can be terminated in
// the middle of parsing. File blobs are cloned by reference by the browser.
export async function openFiles(
  request: ImportRequest | TorontoFile,
  signal: AbortSignal,
): Promise<PublicCollection> {
  signal.throwIfAborted();
  let worker: Worker;
  try {
    if (typeof Worker === 'undefined') throw new Error('No worker');
    worker = new Worker(new URL('./calendar.worker', import.meta.url), { type: 'module' });
  } catch {
    return 'toronto' in request ? readToronto(request) : readFiles(request, signal);
  }
  let timer: ReturnType<typeof setTimeout> | undefined;
  let abort: () => void = () => {};
  try {
    return await new Promise<PublicCollection>((resolve, reject) => {
      abort = () => reject(signal.reason);
      signal.addEventListener('abort', abort, { once: true });
      const fail = () => reject(new Error('Could not read calendars'));
      timer = setTimeout(fail, 15_000);
      worker.onerror = (event) => {
        event.preventDefault();
        fail();
      };
      worker.onmessageerror = fail;
      worker.onmessage = ({ data }: MessageEvent<PublicCollection | null>) =>
        data ? resolve(data) : fail();
      worker.postMessage(request);
    });
  } finally {
    clearTimeout(timer);
    signal.removeEventListener('abort', abort);
    worker.terminate();
  }
}
