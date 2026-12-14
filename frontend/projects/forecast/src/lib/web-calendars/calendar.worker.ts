import { readFiles, type ImportRequest } from './import-calendar';
import { readToronto, type TorontoFile } from './toronto-file';

addEventListener('message', async ({ data }: MessageEvent<ImportRequest | TorontoFile>) => {
  try {
    postMessage(
      'toronto' in data ? readToronto(data) : await readFiles(data, new AbortController().signal),
    );
  } catch {
    postMessage(null);
  }
});
