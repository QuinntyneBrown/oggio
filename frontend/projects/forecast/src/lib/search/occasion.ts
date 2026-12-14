import { fold, type Topic } from './topics';

const phrases = (list: string) => list.split('|').map((phrase) => ' ' + fold(phrase) + ' ');
const occasions = phrases(
  'festival|parade|concert|premiere|gala|fireworks|celebration|tournament|championship|exhibition|exposition|opening|anniversary|carnival|symphony|orchestra|opera|ballet|circus|cirque|spectacle|fête',
);
const routines = phrases(
  'drop in|leisure|lane swim|public swim|public skate|open gym|shinny|storytime|lesson|lessons|class|classes|club|weekly|practice',
);
const stages: Topic[] = ['Shows', 'Music', 'Community'];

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
  const words = ' ' + text + ' ';
  const has = (list: string[]) => list.some((phrase) => words.includes(phrase));
  return (
    (sessions <= 1 ? 3 : sessions <= 3 ? 2 : sessions <= 7 ? 1 : 0) +
    (has(occasions) ? 3 : 0) +
    (kinds.some((kind) => stages.includes(kind)) ? 2 : 0) +
    (price ? 1 : 0) -
    (has(routines) ? 3 : 0)
  );
}
