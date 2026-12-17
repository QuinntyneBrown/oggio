import type { PublicEvent } from './discovery';
import { instant, validFacts, validTimes, validZone } from './facts';
import type { PublicScore } from './score';

/** A named group of places that has upcoming events, such as Greater Toronto. */
export interface Area {
  key: string;
  name: string;
  count: number;
}

/** One stored event. It says when it was last checked, never that it suits a household. */
export interface AreaEvent extends PublicEvent {
  /** The first characters of the event's ID, which open its score and its Share page. */
  id?: string;
  score?: PublicScore;
  checkedAt: string;
  /** Why the time may be wrong: sources disagree, or a holiday may close the venue. */
  check?: 'start time' | 'opening hours';
}

/** Every upcoming event in an area, soonest first. */
export interface AreaEvents {
  key: string;
  name: string;
  timeZone: string;
  /** When Oggio read the events, in the area's own time. */
  asOf: string;
  events: AreaEvent[];
}

function text(value: unknown): value is string {
  return typeof value === 'string' && !!value.trim();
}

export function readAreas(value: unknown): Area[] {
  const areas = value as Area[];
  if (
    !Array.isArray(areas) ||
    !areas.every((area) => text(area?.key) && text(area.name) && Number.isSafeInteger(area.count))
  )
    throw new Error('Incomplete list of areas');
  return areas;
}

/** The same words as a pick shows for these ages. */
function ages(min: number, max: number) {
  if (max >= 99) return min ? `Ages ${min}+` : 'All ages';
  return `Ages ${min}–${max}`;
}

// Sessions of one activity arrive together, so a large area stays small to download. An event
// that cannot be shown is left out, and the rest still are.
function sessions(entry: Record<string, unknown>) {
  const { times, checkedAt, check, ...given } = entry ?? {};
  // What the source did not say is missing from the answer.
  const shared = {
    price: null,
    category: null,
    audience: null,
    provider: null,
    ...given,
    checkedAt,
    ...((check === 'start time' || check === 'opening hours') && { check }),
  } as Omit<AreaEvent, 'start' | 'end'>;
  if (!Array.isArray(times) || !instant(checkedAt) || !validFacts(shared)) return [];
  shared.audience ??= ages(shared.minAge, shared.maxAge);
  return times
    .filter((time) => Array.isArray(time) && validTimes(time[0], time[1]))
    .map(([start, end, id, score]) => {
      const event: AreaEvent = {
        ...shared,
        // Midnight with no end is how a source says that it gave only a date.
        start: !end && start.slice(11, 16) === '00:00' ? start.slice(0, 10) : start,
        end,
      };
      if (text(id)) Object.assign(event, { id });
      if (event.id && Number.isFinite(score)) event.score = { number: score };
      return { event, starts: Date.parse(start) };
    });
}

export function readAreaEvents(value: unknown): AreaEvents {
  const data = value as AreaEvents;
  if (
    !text(data?.key) ||
    !text(data.name) ||
    !validZone(data.timeZone) ||
    !instant(data.asOf) ||
    !Array.isArray(data.events)
  )
    throw new Error('Incomplete area');
  const { key, name, timeZone, asOf } = data;
  const events = data.events
    .flatMap((entry) => sessions(entry as unknown as Record<string, unknown>))
    .sort((a, b) => a.starts - b.starts)
    .map(({ event }) => event);
  return { key, name, timeZone, asOf, events };
}
