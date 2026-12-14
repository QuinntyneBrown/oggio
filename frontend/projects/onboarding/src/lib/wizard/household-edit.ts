import type { Household, Step } from '@oggio/api';

/** The first question in a group also links to its other saved answers. */
export function relatedAnswers(state: Household, key: string) {
  const saved = new Map(state.steps.map((step) => [step.key, step]));
  const rows: { key: string; label: string; value: string }[] = [];
  function add(target: string, label?: string) {
    const step = saved.get(target);
    if (!step?.values) return;
    const value =
      target === 'travel' ? (state.travelLimit ?? step.values[0]) + ' min' : step.values.join(', ');
    rows.push({ key: target, label: label ?? step.question, value });
  }
  if (key === 'cars') add('travel', 'Travel limit');
  if (key === 'partner-name') {
    add('partner-age');
    add('partner-interests');
  }
  if (key === 'child1-name') {
    for (const step of state.steps) {
      const child = /^child(\d+)-name$/.exec(step.key);
      if (!child) continue;
      const id = 'child' + child[1];
      if (step.key !== key) add(step.key, 'Child ' + child[1] + '’s first name');
      add(id + '-age');
      add(id + '-interests');
      add(id + '-more', 'Add another child after ' + step.values?.[0] + '?');
    }
  }
  if (key === 'name' || key === 'partner-name' || key === 'child1-name') add('home');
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
