import type { Activity, Household, Personalisation } from '@oggio/api';

export const sections = {
  about: 'You',
  partner: 'Partner',
  children: 'Children',
  location: 'Where you live',
  driving: 'Getting about',
  faith: 'Faith',
} as const;

export type Section = keyof typeof sections;

export interface AnswerLink {
  label: string;
  value: string;
  href: string;
}

/** The summary and the shortcuts in an edit always describe the last confirmed save. */
export function householdAnswers(state: Household) {
  const saved = new Map(state.steps.map((step) => [step.key, step.values]));
  const value = (key: string) => saved.get(key)?.[0] ?? '';
  const person = (id: string) =>
    [value(id + '-name'), value(id + '-age')].filter(Boolean).join(', ');
  const link = (key: Section, answer: string): AnswerLink => ({
    label: sections[key],
    value: answer || 'Not set',
    href: '/household/edit/' + key,
  });
  const home = value('home');
  const people = [link('about', value('name') || 'Add your name')];
  if (home.includes('partner')) {
    const interests = saved.get('partner-interests')?.join(', ');
    people.push(link('partner', [person('partner'), interests].filter(Boolean).join(' · ')));
  }
  if (home.includes('kids')) {
    const children = [];
    for (let i = 1; value('child' + i + '-name'); i++) children.push(person('child' + i));
    people.push(link('children', children.join(' · ')));
  }

  const cars = value('cars');
  const mode = cars === 'None' ? 'No car' : cars === 'One' ? 'One car' : 'Two or more cars';
  const minutes = state.travelLimit ?? value('travel');
  const location = state.placeName || (value('location') ? 'Saved location' : '');
  return [
    { title: 'People', rows: people },
    {
      title: 'Place & travel',
      rows: [
        link('location', location),
        link('driving', cars && minutes ? mode + ' · up to ' + minutes + ' min' : ''),
      ],
    },
    { title: 'Faith', rows: [link('faith', value('faith') || 'Not shared')] },
  ];
}

/** The answers beside an edit, in the order setup asks for them (L2-229). */
export function otherAnswers(state: Household, open: Section): AnswerLink[] {
  const rows = householdAnswers(state).flatMap((group) => group.rows);
  return (['about', 'partner', 'children', 'faith', 'location', 'driving'] as const)
    .filter((key) => key !== open)
    .flatMap((key) => rows.filter((row) => row.label === sections[key]));
}

/** One line for the Personalisation row: what the family likes, how far it goes and what it hid (L2-305). */
export function tasteSummary(view: Personalisation) {
  const named = (chosen: (id: Activity) => boolean) =>
    view.activities
      .filter((activity) => chosen(activity.id))
      .map((activity) => activity.label.toLowerCase())
      .join(', ');
  const only = named((id) => view.only.includes(id));
  const loved = named((id) => view.level[id] === 'love');
  const taste =
    view.mode === 'only'
      ? only
        ? 'Only ' + only
        : 'Nothing chosen yet'
      : loved
        ? 'Loves ' + loved
        : 'A bit of everything';
  return [
    taste,
    'up to ' + view.travel + ' min',
    ...(view.hidden.length ? [view.hidden.length + ' hidden'] : []),
  ].join(' · ');
}

export function childShortcuts(state: Household, index: number): AnswerLink[] {
  const saved = new Map(state.steps.map((step) => [step.key, step.values]));
  const id = 'child' + index;
  const others: string[] = [];
  for (const [key, names] of saved) {
    if (!/^child\d+-name$/.test(key) || !names?.length || key === id + '-name') continue;
    const age = saved.get(key.replace('-name', '-age'))?.[0];
    others.push([names[0], age].filter(Boolean).join(', '));
  }
  const href = '/household/edit/children';
  return [
    {
      label: 'Age',
      value: saved.get(id + '-age')?.[0] ?? 'Not set',
      href: href + '?focus=age-' + index,
    },
    {
      label: 'Interests',
      value: saved.get(id + '-interests')?.join(', ') || 'Not set',
      href: href + '?focus=interests-' + index,
    },
    {
      label: others.length ? 'Other children' : 'Add another child',
      value: others.join(' · '),
      href: others.length ? href : href + '?focus=add',
    },
    {
      label: 'Who’s at home',
      value: saved.get('home')?.[0] ?? 'Not set',
      href: '/household/edit/about',
    },
  ];
}
