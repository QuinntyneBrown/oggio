import { InjectionToken } from '@angular/core';
import type { Reasoner } from './reasoner';
export const REASONS = new InjectionToken<Reasoner>('Local explanations', {
  factory: () => ({
    available: () => window.isSecureContext && 'LanguageModel' in window,
    explain: async (item) => (await import('./local-reasons')).localReasons.explain(item),
  }),
});
