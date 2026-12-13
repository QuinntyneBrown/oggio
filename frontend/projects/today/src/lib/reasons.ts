import { InjectionToken } from '@angular/core';
import { installedModel } from './language-model';
import type { Reasoner } from './reasoner';
export const REASONS = new InjectionToken<Reasoner>('Local explanations', {
  factory: () => ({
    available: async () => !!(await installedModel()),
    explain: async (item) => (await import('./local-reasons')).explain(item),
  }),
});
