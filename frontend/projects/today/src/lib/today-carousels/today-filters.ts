import type { CarouselEvent, TodayCarousel } from '@oggio/api';
import type { ChipRowOption } from '@oggio/components';

/** The vibe chips of L2-415 criterion 1. "all" keeps everything. */
export const VIBES: readonly ChipRowOption[] = [
  { value: 'all', label: 'All' },
  { value: 'outdoors', label: 'Outdoors' },
  { value: 'animals', label: 'Animals' },
  { value: 'creative', label: 'Creative' },
  { value: 'culture', label: 'Culture' },
  { value: 'music', label: 'Music' },
  { value: 'active', label: 'Active' },
  { value: 'free', label: 'Free' },
  { value: 'little', label: 'Little ones' },
];

/** The date chips of L2-415 criterion 5. None is chosen at first. */
export const WHENS: readonly ChipRowOption[] = [
  { value: 'today', label: 'Today' },
  { value: 'weekend', label: 'This weekend' },
  { value: 'week', label: 'This week' },
];

const dayNumber = (date: string) => Date.parse(date.slice(0, 10) + 'T00:00:00Z') / 86_400_000;

/** Whether an event's local date fits the chosen time, counted from the household's date. */
export function fitsWhen(start: string, today: string, when: string | null): boolean {
  if (!when) return true;
  const from = dayNumber(today);
  const at = dayNumber(start);
  if (when === 'today') return at === from;
  if (when === 'week') return at >= from && at < from + 7;
  // This weekend: the Saturday and Sunday of this week, or only Sunday when today is Sunday.
  const weekday = new Date(from * 86_400_000).getUTCDay();
  const saturday = weekday === 0 ? from - 1 : from + (6 - weekday);
  return at >= Math.max(from, saturday) && at <= saturday + 1;
}

export function fitsVibe(vibes: readonly string[] | undefined, vibe: string): boolean {
  return vibe === 'all' || !!vibes?.includes(vibe);
}

/** A row with only the cards the chips keep (L2-415 criteria 4 and 6). Films have no start; restaurants no vibe. */
export function narrow(
  row: TodayCarousel,
  vibe: string,
  when: string | null,
  today: string,
): TodayCarousel {
  if (vibe === 'all' && !when) return row;
  const keep = (event: CarouselEvent) =>
    fitsVibe(event.vibes, vibe) && fitsWhen(event.start, today, when);
  const events = row.events.filter(keep);
  const films = when
    ? []
    : (row.films ?? []).filter((film) => fitsVibe(film.vibes ?? ['culture'], vibe));
  const restaurants = vibe === 'all' ? (row.restaurants ?? []) : [];
  const count = events.length + films.length + restaurants.length;
  return { ...row, events, films, restaurants, count };
}
