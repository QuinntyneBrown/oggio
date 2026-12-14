import { readFiles, type ImportRequest } from './import-calendar';
import { readToronto, type TorontoFile } from './toronto-file';
import { parsePage, type PageRequest } from './provider-page';

addEventListener(
  'message',
  async ({ data }: MessageEvent<ImportRequest | TorontoFile | PageRequest>) => {
    try {
      postMessage(
        'source' in data
          ? parsePage(data)
          : 'toronto' in data
            ? readToronto(data)
            : await readFiles(data, new AbortController().signal),
      );
    } catch {
      postMessage(null);
    }
  },
);
