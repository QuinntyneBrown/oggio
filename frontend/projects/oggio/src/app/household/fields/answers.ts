import type { Household, PersonAnswer } from '@oggio/api';

export const homes = [
  { value: 'solo', label: 'Just me', icon: 'user' },
  { value: 'partner', label: 'Me and a partner', icon: 'users' },
  { value: 'kids', label: 'Me and my kids', icon: 'baby' },
  { value: 'family', label: 'Me, a partner and kids', icon: 'home' },
] as const;
export const faiths = [
  'Christian',
  'Catholic',
  'Jewish',
  'Muslim',
  'Hindu',
  'Sikh',
  'Buddhist',
  'Something else',
  'No faith',
].map((value) => ({ label: value, value }));

export const interests = [
  'Animals',
  'Nature walks',
  'Painting',
  'Dancing',
  'Live music',
  'Swimming',
  'Dinosaurs',
  'Lego',
  'Football',
  'Cooking',
  'Cycling',
  'Theatre',
  'Science',
  'Books',
  'Markets',
  'Films',
];

export interface Person {
  name: string;
  age: string;
  interests: string[];
  savedIndex: number;
  savedName: string;
  originalInterests: string[];
}

export function newChild(): Person {
  return { name: '', age: '0', interests: [], savedIndex: 0, savedName: '', originalInterests: [] };
}

export function savedAnswers(household: Household) {
  const steps = new Map(household.steps.map((step) => [step.key, step.values ?? []]));
  const first = (key: string) => steps.get(key)?.[0] ?? '';
  function person(prefix: string, index = 0): Person {
    const name = first(prefix + '-name');
    const selected = steps.get(prefix + '-interests') ?? [];
    return {
      name,
      age: first(prefix + '-age') || (index ? '0' : ''),
      interests: selected.slice(),
      originalInterests: selected,
      savedName: name,
      savedIndex: name ? index : 0,
    };
  }
  const children: Person[] = [];
  for (let i = 1; steps.has('child' + i + '-name'); i++) children.push(person('child' + i, i));
  return {
    name: first('name'),
    home: homes.find(({ label }) => label === first('home'))?.value ?? '',
    partner: person('partner'),
    children: children.length ? children : [newChild()],
    faith: steps.get('faith') ?? [],
    savedLocation: !!steps.get('location')?.length,
    place: '',
    cars: first('cars') === 'None' ? 0 : first('cars') === 'Two or more' ? 2 : 1,
    minutes: household.travelLimit || Number(first('travel')) || 25,
  };
}

export function validAge(age: string, partner: boolean) {
  return /^\d{1,3}$/.test(age) && (partner ? +age >= 18 && +age <= 120 : +age <= 17);
}

export function answerFor(person: Person): PersonAnswer {
  return { name: person.name.trim(), age: +person.age, interests: person.interests };
}

export function answerForChildren(children: Person[], original: Person[]): PersonAnswer[] {
  // A removed child can leave the same slot to a sibling or a new child.
  // Include the original position only when the names no longer disambiguate it.
  const remaining = new Set(children.map((child) => child.savedIndex));
  const removed = original.some((child) => child.savedIndex && !remaining.has(child.savedIndex));
  const needsIndex =
    removed && children.some((child) => !child.savedIndex || child.name.trim() !== child.savedName);
  return children.map((child) =>
    needsIndex ? { ...answerFor(child), previousIndex: child.savedIndex } : answerFor(child),
  );
}

export function removalMessage(before: string, after: string) {
  const partner = ['partner', 'family'].includes(before) && !['partner', 'family'].includes(after);
  const children = ['kids', 'family'].includes(before) && !['kids', 'family'].includes(after);
  if (!partner && !children) return '';
  const who = partner ? (children ? 'your partner and children' : 'your partner') : 'your children';
  return (
    'Saving removes the saved answers for ' +
    who +
    '. We’ll keep their weekly plans under Everyone.'
  );
}
