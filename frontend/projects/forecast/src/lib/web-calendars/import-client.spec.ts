// Unit Test: import worker client with a local fallback. A parser check with no implemented L2 behaviour of its own, so it carries no trace.
import { openFiles } from './import-client';
import type { ImportRequest } from './import-calendar';

const request: ImportRequest = {
  files: [{ name: 'calendar.json', size: 2, text: async () => '[]' } as File],
  days: 7,
  zone: 'America/Toronto',
  now: Date.parse('2026-07-11T12:00:00Z'),
};
afterEach(() => {
  vi.useRealTimers();
  vi.unstubAllGlobals();
});

it('uses the same local parser if workers are not supported', async () => {
  vi.stubGlobal('Worker', undefined);
  await expect(openFiles(request, new AbortController().signal)).resolves.toMatchObject({
    events: [],
    skippedFiles: 1,
  });
});

it('terminates parsing on cancellation and timeout without retrying a slow file on the UI thread', async () => {
  vi.useFakeTimers();
  const terminate = vi.fn();
  const send = vi.fn();
  vi.stubGlobal(
    'Worker',
    class {
      postMessage = send;
      terminate = terminate;
    },
  );
  const controller = new AbortController();
  const pending = openFiles(request, controller.signal);
  expect(send).toHaveBeenCalledOnce();
  controller.abort();
  await expect(pending).rejects.toMatchObject({ name: 'AbortError' });
  expect(terminate).toHaveBeenCalledOnce();
  const timed = expect(openFiles(request, new AbortController().signal)).rejects.toThrow();
  await vi.advanceTimersByTimeAsync(15000);
  await timed;
  expect(terminate).toHaveBeenCalledTimes(2);
  await expect(openFiles(request, controller.signal)).rejects.toThrow();
  expect(send).toHaveBeenCalledTimes(2);
});
