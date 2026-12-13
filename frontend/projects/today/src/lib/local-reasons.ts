import type { LanguageModel } from './language-model';
import type { Reasoner } from './reasoner';

export const localReasons: Reasoner = {
  available: () => window.isSecureContext && 'LanguageModel' in window,
  async explain(item) {
    const model = (window as Window & { LanguageModel?: LanguageModel }).LanguageModel;
    const options = {
      expectedInputs: [{ type: 'text', languages: ['en'] }],
      expectedOutputs: [{ type: 'text', languages: ['en'] }],
    };
    if (!model || (await model.availability(options)) !== 'available') return item.reason;
    const signal = AbortSignal.timeout(6000);
    const session = await model.create({ ...options, signal });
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
  },
};
