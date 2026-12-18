import { classify, fold, type Topic } from './topics';

const phrases = (list: string) => list.split('|').map((phrase) => ' ' + fold(phrase) + ' ');
const occasions = phrases(
  'festival|parade|concert|premiere|gala|fireworks|celebration|tournament|championship|exhibition|exposition|opening|anniversary|carnival|symphony|orchestra|opera|ballet|circus|cirque|spectacle|fête',
);
const routines = phrases(
  'drop in|leisure|lane swim|public swim|public skate|open gym|shinny|storytime|lesson|lessons|class|classes|club|weekly|practice',
);
const stages: Topic[] = ['Shows', 'Music', 'Community'];
const has = (text: string, list: string[]) => {
  const words = ' ' + text + ' ';
  return list.some((phrase) => words.includes(phrase));
};
/** Whether folded text reads as a drop-in, a class or a weekly session. */
export const isRoutine = (text: string) => has(text, routines);
/** Whether folded text reads as a one-off occasion, such as a festival or a concert. */
export const isOccasion = (text: string) => has(text, occasions);

/**
 * Fixed rules over one listing's own facts. A rare, ticketed event scores high and an
 * everyday drop-in scores low. `text` is already folded and `sessions` counts the
 * activity across the whole loaded period.
 */
export function occasionScore(
  text: string,
  kinds: Topic[],
  price: number | null,
  sessions: number,
) {
  return (
    (sessions <= 1 ? 3 : sessions <= 3 ? 2 : sessions <= 7 ? 1 : 0) +
    (isOccasion(text) ? 3 : 0) +
    (kinds.some((kind) => stages.includes(kind)) ? 2 : 0) +
    (price ? 1 : 0) -
    (isRoutine(text) ? 3 : 0)
  );
}

/** Repeated sessions of one drop-in share a name, whatever the pool or rink. `title` is folded. */
export function activityKey(title: string) {
  return title.replace(/^(leisure swim|leisure skate|open gym|shinny) .+$/, '$1');
}

export interface OccasionFacts {
  title: string;
  category: string | null;
  interests: string[];
  price: number | null;
}

/** One score for each event, in order. Rarity counts sessions across the whole list. */
export function occasionScores(events: OccasionFacts[]) {
  const keys = events.map((event) => activityKey(fold(event.title)));
  const sessions = new Map<string, number>();
  for (const key of keys) sessions.set(key, (sessions.get(key) ?? 0) + 1);
  return events.map((event, index) =>
    occasionScore(
      fold(event.title + ' ' + (event.category ?? '')),
      classify(fold([event.title, event.category, ...event.interests].join(' '))),
      event.price,
      sessions.get(keys[index])!,
    ),
  );
}
