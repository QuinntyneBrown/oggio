import { readFiles, type ImportRequest } from './import-calendar';

addEventListener('message', async ({ data }: MessageEvent<ImportRequest>) => {
  try {
    postMessage(await readFiles(data, new AbortController().signal));
  } catch {
    postMessage(null);
  }
});
