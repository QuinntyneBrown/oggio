import type { Pick } from '@oggio/api';
import { english, installedModel } from './language-model';

export async function explain(item: Pick) {
  const model = await installedModel();
  if (!model) return item.reason;
  const signal = AbortSignal.timeout(6000);
  const session = await model.create({ ...english, signal });
  try {
    const text = await session.prompt(
      'Rewrite this explanation as one short sentence. Preserve names, interests, minutes and travel mode. Add no facts. Return only plain text. ' +
        JSON.stringify(item.reason),
      { signal },
    );
    const clean = text.trim();
    const numbers = (s: string) => s.match(/\d+/g)?.join(',');
    if (
      !clean ||
      clean.length > 135 ||
      /[\r\n<>]/.test(clean) ||
      numbers(clean) !== numbers(item.reason) ||
      !clean.toLowerCase().includes(item.travel)
    )
      return item.reason;
    return clean;
  } finally {
    session.destroy();
  }
}
