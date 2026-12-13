// Acceptance Test
// Traces to: L2-073, L2-074
import { explain } from './local-reasons';
import { installedModel } from './language-model';
import type { Pick } from '@oggio/api';

const pick: Pick = {
  title: 'Animal tales storytime',
  venue: 'Library',
  minutes: 6,
  travel: 'drive',
  price: 'Free',
  when: '11:00 AM – 11:45 AM',
  reason: 'Ada loves animals, a 6-minute drive away.',
  verifiedToday: true,
  sample: false,
  confidence: 'Verified',
  url: 'https://example.org/tales',
};
afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

it.each(['downloading', 'downloadable', 'unavailable'])(
  'never starts a model when %s',
  async (status) => {
    const create = vi.fn();
    vi.stubGlobal('isSecureContext', true);
    vi.stubGlobal('LanguageModel', { availability: async () => status, create });
    expect(await installedModel()).toBeUndefined();
    expect(await explain(pick)).toBe(pick.reason);
    expect(create).not.toHaveBeenCalled();
  },
);

it.each([
  '',
  'a 7-minute drive',
  '6 minutes away',
  '<b>6 minutes drive</b>',
  '6-minute\ndrive',
  '6-minute drive\r',
  '\n6-minute drive',
  'A 6-minute driveway.',
  '6 drive' + ' '.repeat(130),
  '6 drive' + 'x'.repeat(130),
])('rejects unsafe wording and releases the model: %s', async (text) => {
  const destroy = vi.fn();
  vi.stubGlobal('isSecureContext', true);
  vi.stubGlobal('LanguageModel', {
    availability: async () => 'available',
    create: async () => ({ prompt: async () => text, destroy }),
  });
  expect(await explain(pick)).toBe(pick.reason);
  expect(destroy).toHaveBeenCalledOnce();
});

it('times out an unresponsive prompt and releases the session', async () => {
  const timer = new AbortController();
  const timeout = vi.spyOn(AbortSignal, 'timeout').mockReturnValue(timer.signal);
  const destroy = vi.fn();
  const prompt = vi.fn(() => new Promise<string>(() => {}));
  vi.stubGlobal('isSecureContext', true);
  vi.stubGlobal('LanguageModel', {
    availability: async () => 'available',
    create: async () => ({ prompt, destroy }),
  });
  const result = explain(pick);
  await vi.waitFor(() => expect(prompt).toHaveBeenCalledOnce());
  expect(timeout).toHaveBeenCalledWith(6000);
  timer.abort();
  expect(await result).toBe(pick.reason);
  expect(destroy).toHaveBeenCalledOnce();
});
