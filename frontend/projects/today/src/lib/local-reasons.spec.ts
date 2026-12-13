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
afterEach(() => vi.unstubAllGlobals());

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
