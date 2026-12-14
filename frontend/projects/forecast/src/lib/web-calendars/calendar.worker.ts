import { readFiles, type ImportRequest } from './import-calendar';
import { readPublished, type PublishedFile } from './published-calendar';
import { parsePage, type PageRequest } from './provider-page';

addEventListener(
  'message',
  async ({ data }: MessageEvent<ImportRequest | PublishedFile | PageRequest>) => {
    try {
      postMessage(
        'source' in data
          ? parsePage(data)
          : 'published' in data
            ? readPublished(data)
            : await readFiles(data, new AbortController().signal),
      );
    } catch {
      postMessage(null);
    }
  },
);
