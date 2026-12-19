import { classify, fold, isOccasion, isRoutine, type Topic } from '@oggio/api';
import type { PickedEvent } from './carousels-api';

export interface TitleCount {
  title: string;
  count: number;
}
export interface SimilarTitles {
  /** The event's own title first, then the others of its kind. */
  titles: TitleCount[];
  /** Whether any title besides the event's own was found. */
  found: boolean;
}

/** Topics that cover almost everything, so sharing one says little about two events. */
const broad: Topic[] = ['Family', 'Community'];

interface Group {
  title: string;
  count: number;
  categories: Set<string>;
  topics: Set<Topic>;
  text: string;
}

/**
 * The titles of the loaded events that are of the same kind as `event`, worked out by fixed rules
 * (L2-404 criterion 2): a shared category or topic, recurring, and not a one-off occasion.
 */
export function similarTitles(
  event: PickedEvent,
  events: PickedEvent[],
  limit = 20,
): SimilarTitles {
  const groups = new Map<string, Group>();
  for (const item of events.includes(event) ? events : [event, ...events]) {
    const key = item.title.trim().toLowerCase();
    const category = item.facts?.category?.trim().toLowerCase();
    const text = fold(
      [item.title, item.facts?.category ?? '', ...(item.facts?.activity ?? [])].join(' '),
    );
    let group = groups.get(key);
    if (!group) {
      group = {
        title: item.title.trim(),
        count: 0,
        categories: new Set(),
        topics: new Set(),
        text,
      };
      groups.set(key, group);
    }
    group.count++;
    if (category) group.categories.add(category);
    for (const topic of classify(text)) if (!broad.includes(topic)) group.topics.add(topic);
  }
  const own = groups.get(event.title.trim().toLowerCase())!;
  const kin = [...groups.values()].filter(
    (group) =>
      group !== own &&
      ([...group.categories].some((category) => own.categories.has(category)) ||
        [...group.topics].some((topic) => own.topics.has(topic))) &&
      (group.count >= 2 || isRoutine(group.text)) &&
      !isOccasion(group.text),
  );
  kin.sort((a, b) => b.count - a.count || a.title.localeCompare(b.title));
  const titles = [own, ...kin.slice(0, limit - 1)].map(({ title, count }) => ({ title, count }));
  return { titles, found: titles.length > 1 };
}
