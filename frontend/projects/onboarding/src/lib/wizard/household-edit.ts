import type { Household, Step } from '@oggio/api';

/** Show the edited group's answers first, followed by shortcuts to the rest of the household. */
export function relatedAnswers(state: Household, key: string) {
  const saved = new Map(state.steps.map((step) => [step.key, step]));
  const rows: { key: string; label: string; value: string }[] = [];
  const seen = new Set([key]);
  function add(target: string, label?: string, summary?: string) {
    const step = saved.get(target);
    if (seen.has(target) || !step?.values?.length) return;
    seen.add(target);
    const value = summary ?? step.values.join(', ');
    rows.push({ key: target, label: label ?? step.question, value });
  }
  function addTravel() {
    const minutes = state.travelLimit ?? saved.get('travel')?.values?.[0];
    if (minutes != null) add('travel', 'Travel limit', minutes + ' min');
  }
  if (key === 'cars') addTravel();
  if (key === 'partner-name') {
    add('partner-age');
    add('partner-interests');
  }
  const children: string[] = [];
  for (const step of state.steps) {
    const child = /^child(\d+)-name$/.exec(step.key);
    if (!child || !step.values?.length) continue;
    children.push(step.values[0]);
    if (key === 'child1-name') {
      const id = 'child' + child[1];
      add(step.key, 'Child ' + child[1] + '’s first name');
      add(id + '-age');
      add(id + '-interests');
      add(id + '-more', 'Add another child after ' + step.values[0] + '?');
    }
  }
  if (key === 'name' || key === 'partner-name' || key === 'child1-name') add('home');
  add('name', 'You');
  add('home');
  add('partner-name', 'Partner');
  add('child1-name', 'Children', children.join(', '));
  add('faith', 'Faith');
  // A location answer may contain coordinates or a postal code. Only show its public place name.
  add('location', 'Where you live', state.placeName || 'Saved location');
  add('cars', 'Cars');
  addTravel();
  return rows;
}

/** Warn before branch changes and clear only the affected drafts once saved. */
export function removal(step: Step | undefined, choice: string, steps: Step[]) {
  const before = step?.values?.[0];
  if (!step || !before || !choice || before === choice) return;
  if (step.key === 'home') {
    const partner = before.includes('partner') && !choice.includes('partner');
    const kids = before.includes('kids') && !choice.includes('kids');
    if (!partner && !kids) return;
    return {
      who: partner ? (kids ? 'your partner and children' : 'your partner') : 'your children',
      drops: (key: string) =>
        (partner && key.startsWith('partner-')) || (kids && key.startsWith('child')),
    };
  }
  const child = /^child(\d+)-more$/.exec(step.key);
  if (child && choice === 'No') {
    const id = 'child' + child[1];
    const name = steps.find((s) => s.key === id + '-name')?.values?.[0];
    return {
      who: 'the children listed after ' + name,
      drops: (key: string) => Number(/^child(\d+)-/.exec(key)?.[1]) > Number(child[1]),
    };
  }
  return;
}
