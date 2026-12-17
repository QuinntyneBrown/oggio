import type { Step } from './step';
export interface Household {
  next: string | null;
  steps: Step[];
  total?: number;
  placeName?: string | null;
  travelLimit?: number | null;
  returnToHousehold?: boolean;
}

const labels = {
  about: 'About you',
  partner: 'Your partner',
  children: 'Children',
  faith: 'Faith',
  location: 'Where you live',
  driving: 'Getting about',
  commitments: 'Weekly plans',
} as const;

export type SetupGroupKey = keyof typeof labels;

/** A saved field may belong to a pre-grouped household. Only group keys are routes. */
export function setupGroupKey(key: string | null | undefined): SetupGroupKey | null {
  if (!key) return null;
  if (Object.hasOwn(labels, key)) return key as SetupGroupKey;
  if (key === 'name' || key === 'home') return 'about';
  if (key.startsWith('partner-')) return 'partner';
  if (/^child\d+-/.test(key)) return 'children';
  if (key === 'cars' || key === 'travel' || key === 'drive') return 'driving';
  return null;
}

/** One destination for Welcome, sign-in, an obsolete link or an unreached group. */
export function setupRoute(state: Household): string[] {
  const key = setupGroupKey(state.next);
  if (!key) return ['/today'];
  if (state.returnToHousehold && (key === 'partner' || key === 'children'))
    return ['/household/edit', key];
  return ['/setup', key];
}

export function setupProgress(state: Household | undefined, key: string) {
  const home = state?.steps.find((step) => step.key === 'home')?.values?.[0] ?? '';
  const groups: SetupGroupKey[] = ['about'];
  if (home.includes('partner')) groups.push('partner');
  if (home.includes('kids')) groups.push('children');
  groups.push('faith', 'location', 'driving', 'commitments');
  const current = Math.max(0, groups.indexOf(setupGroupKey(key) ?? 'about'));
  return {
    sections: groups.map((group) => labels[group]),
    current,
    number: current + 1,
    total: groups.length,
    previous: groups[current - 1],
  };
}

/** A learned travel limit can lie between ticks. The next edit rejoins the five-minute scale. */
export function travelStep(current: number, value: number): number {
  if (value === current) return current;
  if (Math.abs(value - current) === 1)
    return (value > current ? Math.ceil(value / 5) : Math.floor(value / 5)) * 5;
  return Math.round(value / 5) * 5;
}
