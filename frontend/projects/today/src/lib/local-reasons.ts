import type { Pick } from '@oggio/api';
import { english, installedModel } from './language-model';

async function openSession(signal: AbortSignal) {
  const model = await installedModel();
  if (!model || signal.aborted) return;
  const session = await model.create({ ...english, signal });
  if (!signal.aborted) return session;
  session.destroy();
  return;
}

export async function explain(item: Pick) {
  const signal = AbortSignal.timeout(6000);
  // Bound the entire operation even if the browser ignores the abort request.
  const expired = new Promise<undefined>((resolve) =>
    signal.addEventListener('abort', () => resolve(undefined), { once: true }),
  );
  const session = await Promise.race([openSession(signal), expired]);
  if (!session) return item.reason;
  try {
    const text = await Promise.race([
      session.prompt(
        'Rewrite this explanation as one short sentence. Preserve names, interests, minutes and travel mode. Add no facts. Return only plain text. ' +
          JSON.stringify(item.reason),
        { signal },
      ),
      expired,
    ]);
    if (!text || text.length > 135 || /[\r\n<>]/.test(text)) return item.reason;
    const clean = text.trim();
    const sentences = new Intl.Segmenter('en', { granularity: 'sentence' });
    const numbers = (s: string) => s.match(/\p{Nd}+/gu)?.join(',');
    if (
      !clean ||
      [...sentences.segment(clean)].length > 2 ||
      numbers(clean) !== numbers(item.reason) ||
      !clean
        .toLowerCase()
        .split(/[^\p{L}\p{M}\p{N}_]+/u)
        .includes(item.travel)
    )
      return item.reason;
    return clean;
  } finally {
    session.destroy();
  }
}
