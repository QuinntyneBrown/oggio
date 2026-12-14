import type { Step } from './step';
export interface Household {
  next: string | null;
  steps: Step[];
  total?: number;
  placeName?: string | null;
  travelLimit?: number | null;
  returnToHousehold?: boolean;
}

// The API only exposes questions the household can open, plus the current path length.
export function setupProgress(state: Household | undefined, key: string) {
  const steps = state?.steps ?? [];
  const home = steps.find((step) => step.key === 'home')?.values?.[0] ?? '';
  const sections = [
    'About you',
    ...(home.includes('partner') ? ['Your partner'] : []),
    ...(home.includes('kids') ? ['Children'] : []),
    'Faith',
    'Where you live',
    'Getting about',
    'Weekly plans',
  ];
  const section = key.startsWith('child')
    ? 'Children'
    : key.startsWith('partner-')
      ? 'Your partner'
      : key === 'faith'
        ? 'Faith'
        : key === 'location'
          ? 'Where you live'
          : key === 'cars' || key === 'travel'
            ? 'Getting about'
            : key === 'commitments'
              ? 'Weekly plans'
              : 'About you';
  return {
    sections,
    current: Math.max(0, sections.indexOf(section)),
    number: steps.findIndex((step) => step.key === key) + 1,
    total: state?.total ?? steps.length,
  };
}
