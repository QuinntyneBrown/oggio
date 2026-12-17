import type { CalendarEvent, PublicScore } from '@oggio/api';
import { addDays, parseIntent, type Refinement, type SearchFilters, timeOfDay } from './intent';
import { activityKey, occasionScore } from './occasion';
import { classify, contains, fold, type Topic, topics } from './topics';

export interface SearchEvent extends CalendarEvent {
  id?: string;
  score?: PublicScore;
  /** Travel time from home. Missing when there is no home to measure from. */
  minutes?: number;
  verifiedToday?: boolean;
  /** When an event found by area was last checked, and why its time may be wrong. */
  checkedAt?: string;
  check?: string;
}

export interface SearchRequest {
  filters: SearchFilters;
  refinement?: Refinement;
  now: number;
}

export interface SearchResult {
  ids: number[];
  counts: { name: Topic; count: number }[];
  constraints: string[];
  /** When the first event leaves this result or its activity counts. */
  validUntil?: number;
}

function indexEvent(event: SearchEvent, id: number) {
  const venue = fold(event.venue);
  const title = fold(event.title);
  const activity = fold([title, event.category, ...event.interests].join(' '));
  const family = event.minAge < 13;
  const kinds = classify(activity).filter((kind) => kind !== 'Family' || family);
  if (family && !kinds.includes('Family')) kinds.push('Family');
  const words = ' ' + fold([activity, ...kinds].join(' ')) + ' ';
  const location = ' ' + fold([venue, event.provider].join(' ')) + ' ';
  // The API serializes with the event's own local offset. A traveller's device zone is irrelevant.
  const date = event.start.slice(0, 10);
  const timed = event.start.length > 10;
  const hour = Number(event.start.slice(11, 13));
  const minute = hour * 60 + Number(event.start.slice(14, 16));
  // A date alone sorts into its own morning, not the evening before.
  const starts = Date.parse(timed ? event.start : date + 'T12:00:00Z');
  return {
    id,
    event,
    timed,
    title,
    words,
    location,
    date,
    minute,
    starts,
    expires: expiry(event, starts),
    period: timeOfDay(hour),
    kinds,
    occasion: 0,
  };
}

type Indexed = ReturnType<typeof indexEvent>;

/**
 * A household must leave in time for the start. Anyone else can drop in until the end or, when
 * nobody published one, until the day is over. A date alone has no zone to say when that is, so it
 * stays until the next day's events replace it.
 */
function expiry({ minutes, start, end }: SearchEvent, starts: number) {
  if (start.length === 10) return Infinity;
  if (minutes !== undefined) return starts - minutes * 60000;
  if (end) return Date.parse(end);
  const zone = /(?:Z|[+-]\d\d:\d\d)$/.exec(start)?.[0] ?? 'Z';
  return Date.parse(addDays(start.slice(0, 10), 1) + 'T00:00:00' + zone);
}

const audiences = new Map<string, [number, number]>([
  ['baby', [0, 1]],
  ['babies', [0, 1]],
  ['infant', [0, 1]],
  ['infants', [0, 1]],
  ['toddler', [1, 3]],
  ['toddlers', [1, 3]],
  ['preschool', [0, 5]],
  ['preschooler', [3, 5]],
  ['preschoolers', [3, 5]],
  ['teen', [13, 17]],
  ['teens', [13, 17]],
  ['teenager', [13, 17]],
  ['teenagers', [13, 17]],
]);
const dayName = { weekday: 'short', month: 'short', day: 'numeric', timeZone: 'UTC' } as const;
const thisYear = new Intl.DateTimeFormat('en-US', dayName);
const otherYear = new Intl.DateTimeFormat('en-US', { ...dayName, year: 'numeric' });

/**
 * Dates as dateLabel writes them on a card. The search runs in a worker, which need not load
 * Angular for this. "No matching date" stays as it is.
 */
function dateNames(dates: Iterable<string>, today: string) {
  return [...dates].map((date) => {
    const day = Date.parse(date + 'T00:00:00Z');
    if (Number.isNaN(day)) return date;
    return (date.slice(0, 4) === today.slice(0, 4) ? thisYear : otherYear).format(day);
  });
}

const familyTerms = new Set(['kid', 'kids', 'child', 'children', 'family', 'families']);

// A venue named "Swimming Pool" may host yoga. Expand activity synonyms
// only in descriptions of the activity itself. Venue searches stay literal.
function matches(item: Indexed, term: string) {
  if (familyTerms.has(term)) return item.kinds.includes('Family');
  const range = audiences.get(term);
  if (range) {
    const { minAge, maxAge } = item.event;
    return minAge <= range[1] && maxAge >= range[0];
  }
  if (term === 'libraries') return contains(item.location, term);
  return contains(item.words, term) || item.location.includes(' ' + term + ' ');
}

function activity(item: Indexed) {
  return activityKey(item.title);
}

// Bipartite matching of dates to distinct activities. If a later date has one
// choice, an earlier flexible day can move to its next-best candidate. Prefer
// the input's ranking when no swap is needed. Never add a nonmatching event.
function daily(items: Indexed[]) {
  const options = new Map<string, Map<string, number>>();
  for (const item of items) {
    const key = activity(item);
    let day = options.get(item.date);
    if (!day) options.set(item.date, (day = new Map()));
    if (!day.has(key)) day.set(key, item.id);
  }
  const owner = new Map<string, string>();
  const chosen = new Map<string, number>();
  const dates = [...options.keys()].sort();
  function assign(date: string, visited: Set<string>): boolean {
    if (visited.has(date)) return false;
    visited.add(date);
    const activities = options.get(date)!;
    for (const [key, id] of activities) {
      if (owner.has(key)) continue;
      owner.set(key, date);
      chosen.set(date, id);
      return true;
    }
    for (const [key, id] of activities) {
      if (assign(owner.get(key)!, visited)) {
        owner.set(key, date);
        chosen.set(date, id);
        return true;
      }
    }
    return false;
  }
  for (const date of dates) assign(date, new Set());
  // If every available title is taken, a real repeat beats an invented alternative.
  return dates.map((date) => chosen.get(date) ?? options.get(date)!.values().next().value!);
}

function varied(items: Indexed[]) {
  // Every activity gets a turn before repeated swim sessions or duplicate performances.
  const rounds: number[][] = [];
  const seen = new Map<string, number>();
  for (const item of items) {
    const key = activity(item);
    const count = seen.get(key) ?? 0;
    (rounds[count] ??= []).push(item.id);
    seen.set(key, count + 1);
  }
  return rounds.flat();
}

export class EventIndex {
  private readonly records: Indexed[];
  constructor(
    events: SearchEvent[],
    private readonly first: string,
    private readonly days = 30,
  ) {
    this.records = events.map(indexEvent);
    // Rarity counts every loaded session, so a filter never makes a daily swim look rare.
    const sessions = new Map<string, number>();
    for (const item of this.records)
      sessions.set(activity(item), (sessions.get(activity(item)) ?? 0) + 1);
    for (const item of this.records)
      item.occasion = occasionScore(
        fold(item.event.title + ' ' + (item.event.category ?? '')),
        item.kinds,
        item.event.price,
        sessions.get(activity(item))!,
      );
  }

  search({ filters, refinement: plan, now }: SearchRequest): SearchResult {
    const intent = parseIntent(filters.query, this.first, this.days);
    const budget = filters.free || plan?.free ? 0 : intent.maxPrice;
    const distance = Math.min(
      filters.near ? 15 : Infinity,
      plan?.withinMinutes ?? Infinity,
      intent.maxMinutes ?? Infinity,
    );
    const exclude = [...intent.excluded, ...(plan?.exclude ?? []).map(fold)];
    const keywords = plan?.keywords?.map(fold).filter(Boolean) ?? [];
    const suggestions = plan?.topics ?? [];
    const narrowed = keywords.length + suggestions.length > 0;
    const groups = intent.alternatives.map((group) =>
      group.filter((term) => familyTerms.has(term) || audiences.has(term)),
    );
    const hits: Indexed[] = [];
    let validUntil = Infinity;
    const counts = new Map<Topic, number>();
    for (const item of this.records) {
      const { event, date, period, minute, kinds } = item;
      if (
        item.expires <= now ||
        intent.ages.some((age) => age < event.minAge || age > event.maxAge) ||
        (!item.timed &&
          (filters.period ||
            plan?.period ||
            intent.times.size ||
            intent.skipTimes.size ||
            intent.from ||
            intent.until < 1440)) ||
        (filters.day && date !== filters.day) ||
        (plan?.date && date !== plan.date) ||
        (intent.dates.size && !intent.dates.has(date)) ||
        intent.skipDates.has(date) ||
        intent.skipTimes.has(period) ||
        (filters.period && filters.period !== period) ||
        (plan?.period && period !== plan.period) ||
        (intent.times.size && !intent.times.has(period)) ||
        minute < intent.from ||
        minute >= intent.until ||
        (intent.paid && !event.price) ||
        (budget !== undefined && (event.price === null || event.price > budget)) ||
        (Number.isFinite(distance) && (event.minutes ?? Infinity) > distance) ||
        exclude.some((term) => matches(item, term))
      )
        continue;
      if (narrowed) {
        if (groups.length && !groups.some((group) => group.every((term) => matches(item, term))))
          continue;
        if (
          !suggestions.some((topic) => kinds.includes(topic)) &&
          !keywords.some((term) => matches(item, term))
        )
          continue;
      } else if (
        intent.alternatives.length &&
        !intent.alternatives.some((group) => group.every((term) => matches(item, term)))
      )
        continue;

      validUntil = Math.min(validUntil, item.expires);
      for (const kind of kinds) counts.set(kind, (counts.get(kind) ?? 0) + 1);
      if (filters.topic && !kinds.some((kind) => kind === filters.topic)) continue;
      hits.push(item);
    }
    if (filters.sort === 'time') hits.sort((a, b) => a.starts - b.starts);
    if (filters.sort === 'price-high' || filters.sort === 'price-low') {
      // A missing price is usually a paid one that the feed leaves unpublished, so it follows
      // every published price but is never ranked among the free outings.
      const high = filters.sort === 'price-high';
      const cost = (item: Indexed) => {
        const price = item.event.price;
        if (price === null) return high ? 0 : Infinity;
        if (!high) return price;
        return price === 0 ? 1 : -price;
      };
      hits.sort((a, b) => (cost(a) === cost(b) ? 0 : cost(a) - cost(b)) || a.starts - b.starts);
    }
    if (filters.sort === 'memorable')
      hits.sort((a, b) => b.occasion - a.occasion || a.starts - b.starts);
    if (filters.sort === 'casual')
      hits.sort((a, b) => a.occasion - b.occasion || a.starts - b.starts);
    if (filters.sort === 'near')
      hits.sort(
        (a, b) =>
          (a.event.minutes ?? Infinity) - (b.event.minutes ?? Infinity) || a.starts - b.starts,
      );
    const constraints: string[] = [];
    const perDay =
      filters.sort === 'daily' ||
      (filters.sort === 'variety' && (intent.onePerDay || plan?.onePerDay));
    if (perDay)
      constraints.push(
        'One per day from ' +
          hits.length.toLocaleString('en-CA') +
          (hits.length === 1 ? ' match' : ' matches'),
      );
    if (plan?.topics?.length || keywords.length)
      constraints.push('Related to ' + [...(plan?.topics ?? []), ...keywords].join(' or '));
    if (plan?.date && !intent.dates.has(plan.date))
      constraints.push(...dateNames([plan.date], this.first));
    if (plan?.period && !intent.times.has(plan.period)) constraints.push(plan.period);
    if (plan?.free && !filters.free && intent.maxPrice !== 0) constraints.push('Free');
    if (plan?.withinMinutes && distance === plan.withinMinutes && intent.maxMinutes !== distance)
      constraints.push('Within ' + distance + ' min');
    if (intent.dates.size > 5) constraints.push(intent.dates.size + ' dates');
    else if (intent.dates.size) constraints.push(...dateNames(intent.dates, this.first));
    if (intent.ages.length)
      constraints.push((intent.ages.length === 1 ? 'Age ' : 'Ages ') + intent.ages.join(', '));
    if (intent.paid) constraints.push('Paid only');
    if (intent.skipDates.size || intent.skipTimes.size)
      constraints.push(
        'Except ' + [...dateNames(intent.skipDates, this.first), ...intent.skipTimes].join(' and '),
      );
    constraints.push(...intent.times);
    if (intent.from > 0) constraints.push('From ' + formatClock(intent.from));
    if (intent.until < 1440) constraints.push('Before ' + formatClock(intent.until));
    if (intent.maxPrice !== undefined)
      constraints.push(intent.maxPrice === 0 ? 'Free' : 'Up to $' + intent.maxPrice.toFixed(2));
    if (intent.maxMinutes !== undefined) constraints.push('Within ' + intent.maxMinutes + ' min');
    if (exclude.length) constraints.push('Excluding ' + exclude.join(', '));
    return {
      ids: perDay
        ? daily(hits)
        : filters.sort === 'variety'
          ? varied(hits)
          : hits.map((hit) => hit.id),
      counts: topics
        .filter((name) => counts.has(name))
        .map((name) => ({ name, count: counts.get(name) ?? 0 }))
        .sort((a, b) => b.count - a.count),
      constraints,
      validUntil,
    };
  }
}

function formatClock(minutes: number) {
  const hour = Math.floor(minutes / 60);
  return (
    (hour % 12 || 12) + ':' + String(minutes % 60).padStart(2, '0') + (hour >= 12 ? ' pm' : ' am')
  );
}
