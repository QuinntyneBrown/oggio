import { newChild, type Person, type savedAnswers } from './answers';

type Answers = ReturnType<typeof savedAnswers>;

// Preserve in-progress text, including an age that isn't a valid number yet.
// Original interests and identity come only from the saved household.
function entered({ name, age, interests }: Person) {
  return { name, age, interests };
}

function restore(raw: unknown, original: Person): Person {
  const { name, age, interests } = raw as Partial<Person>;
  if (
    typeof name !== 'string' ||
    typeof age !== 'string' ||
    !Array.isArray(interests) ||
    !interests.every((item) => typeof item === 'string')
  )
    throw new Error('Invalid person draft');
  return { ...original, name, age, interests };
}

export function readSetupDraft(group: string, saved: Answers) {
  const key = 'draft.' + group;
  const raw = sessionStorage.getItem(key);
  if (raw === null) return;
  try {
    const draft = JSON.parse(raw) as Record<string, unknown>;
    if (group === 'partner') {
      return { values: { ...saved, partner: restore(draft, saved.partner) } };
    }
    if (group === 'children') {
      const { children, expanded } = draft;
      if (
        Array.isArray(children) &&
        children.length >= 1 &&
        children.length <= 10 &&
        typeof expanded === 'number' &&
        Number.isInteger(expanded) &&
        expanded >= -1 &&
        expanded < children.length
      ) {
        const used = new Set<number>();
        const cards = children.map((child: { savedIndex: number }) => {
          const index = child.savedIndex;
          if (index === 0) return restore(child, newChild());
          const original = saved.children.find((item) => item.savedIndex === index);
          if (!original || used.has(index)) throw new Error('Invalid child draft');
          used.add(index);
          return restore(child, original);
        });
        return { values: { ...saved, children: cards }, expanded };
      }
    }
    if (group === 'driving') {
      const { cars, minutes } = draft;
      if (
        typeof cars === 'number' &&
        [0, 1, 2].includes(cars) &&
        typeof minutes === 'number' &&
        (minutes === saved.minutes || (minutes >= 5 && minutes <= 60 && minutes % 5 === 0))
      )
        return { values: { ...saved, cars, minutes } };
    }
  } catch {
    // An incomplete or outdated entry must never block the saved group.
  }
  return undefined;
}

export function rememberSetup(group: string, value: Answers, expanded: number) {
  const key = 'draft.' + group;
  if (group === 'partner') sessionStorage.setItem(key, JSON.stringify(entered(value.partner)));
  if (group === 'children') {
    const children = value.children.map((child) => ({
      ...entered(child),
      savedIndex: child.savedIndex,
    }));
    sessionStorage.setItem(key, JSON.stringify({ children, expanded }));
  }
  if (group === 'driving') {
    sessionStorage.setItem(key, JSON.stringify({ cars: value.cars, minutes: value.minutes }));
  }
}
