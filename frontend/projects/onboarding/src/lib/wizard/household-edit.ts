import type { Step } from '@oggio/api';

/** Warn before changing the household and drop the affected drafts only after a successful save. */
export function removal(step: Step | undefined, choice: string) {
  const before = step?.values?.[0];
  if (!before || !choice || before === choice) return;
  const partner = before.includes('partner') && !choice.includes('partner');
  const kids = before.includes('kids') && !choice.includes('kids');
  if (!partner && !kids) return;
  return {
    who: partner ? (kids ? 'your partner and children' : 'your partner') : 'your children',
    drops: (key: string) =>
      (partner && (key === 'partner' || key.startsWith('partner-'))) ||
      (kids && key.startsWith('child')),
  };
}
