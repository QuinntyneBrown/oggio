import type { SearchRequest, SearchResult } from './event-index';
import { addDays, periods, timeOfDay, type Refinement } from './intent';
import type { SearchEngine } from './search-engine';
import { classify, fold, topics } from './topics';

const terms = { type: 'array', items: { type: 'string', maxLength: 40 }, maxItems: 6 };
const topicList = { type: 'array', items: { type: 'string', enum: topics }, maxItems: 4 };
const ids = {
  type: 'object',
  properties: {
    ids: { type: 'array', items: { type: 'integer', minimum: 0 }, minItems: 1, maxItems: 8 },
  },
  additionalProperties: false,
  required: ['ids'],
};
const filters = {
  type: 'object',
  properties: {
    topics: topicList,
    keywords: terms,
    exclude: terms,
    date: { type: 'string', description: 'Local YYYY-MM-DD, only when requested.' },
    period: { type: 'string', enum: periods },
    withinMinutes: { type: 'integer', minimum: 1, maximum: 120 },
    free: { type: 'boolean' },
  },
  additionalProperties: false,
};

// Keep the single-turn schema small for implementations with structured output
// but no native tool calls. Both routes run the same validator and worker.
export const planSchema = {
  type: 'object',
  properties: { topics: topicList, keywords: terms, exclude: terms },
  additionalProperties: false,
  required: ['topics', 'keywords', 'exclude'],
};

export const calendarTools = [
  {
    name: 'list_topics',
    description: 'Count available local activities by topic in the selected date range.',
    inputSchema: { type: 'object', properties: {}, additionalProperties: false },
  },
  {
    name: 'list_days',
    description:
      'Count matches, confirmed free options and start periods for the first 31 dates of the last search. No event titles or locations.',
    inputSchema: { type: 'object', properties: {}, additionalProperties: false },
  },
  {
    name: 'plan_days',
    description:
      'After search_events, choose one match per day, maximizing different activities. Call only for a request for a daily plan.',
    inputSchema: { type: 'object', properties: {}, additionalProperties: false },
  },
  {
    name: 'search_events',
    description:
      'Search by related topics OR simple keywords. Exclusions and explicit filters are always applied. Return verified references to the first matching records.',
    inputSchema: filters,
  },
  {
    name: 'compare_events',
    description:
      'Compare times, prices, travel minutes and activity types for up to eight IDs from the last search.',
    inputSchema: ids,
  },
  {
    name: 'prioritize_events',
    description: 'Put the most relevant IDs from the last search first. Call once when finished.',
    inputSchema: ids,
  },
];

export interface Suggestion {
  refinement: Refinement;
  priority: number[];
}

function record(data: unknown): data is Record<string, unknown> {
  return data !== null && typeof data === 'object' && !Array.isArray(data);
}

function invalid(): never {
  throw new Error('Invalid calendar tool arguments');
}

function words(values: unknown) {
  if (values === undefined) return [];
  if (!Array.isArray(values) || values.length > 6) return invalid();
  return values.map((word: unknown) => {
    if (
      typeof word !== 'string' ||
      word.length > 40 ||
      !fold(word) ||
      !/^[-\p{L}\p{M}\p{N} '&’]+$/u.test(word)
    )
      return invalid();
    return fold(word);
  });
}

function validate(data: Record<string, unknown>, first: string, days: number): Refinement {
  if (Object.keys(data).some((key) => !Object.hasOwn(filters.properties, key))) return invalid();
  const { topics: choices = [], period, date, withinMinutes, free } = data;
  if (
    !Array.isArray(choices) ||
    choices.length > 4 ||
    !choices.every((value) => topics.includes(value))
  )
    return invalid();
  const plan: Refinement = {
    topics: choices,
    keywords: words(data['keywords']),
    exclude: words(data['exclude']),
  };
  if (date !== undefined) {
    if (
      typeof date !== 'string' ||
      !/^\d{4}-\d{2}-\d{2}$/.test(date) ||
      date < first ||
      date >= addDays(first, days)
    )
      return invalid();
    plan.date = date;
  }
  if (period !== undefined) {
    plan.period = periods.find((value) => value === period);
    if (!plan.period) return invalid();
  }
  if (withinMinutes !== undefined) {
    if (
      typeof withinMinutes !== 'number' ||
      !Number.isInteger(withinMinutes) ||
      withinMinutes < 1 ||
      withinMinutes > 120
    )
      return invalid();
    plan.withinMinutes = withinMinutes;
  }
  if (free !== undefined) {
    if (typeof free !== 'boolean') return invalid();
    plan.free = free;
  }
  if (
    !choices.length &&
    !plan.keywords?.length &&
    !plan.exclude?.length &&
    !plan.period &&
    !plan.date &&
    !plan.free &&
    !plan.withinMinutes
  )
    return invalid();
  return plan;
}

export class CalendarToolbox {
  private latest?: SearchResult;
  private allowed = new Set<number>();
  private calls = 0;
  suggestion?: Suggestion;

  constructor(
    private readonly engine: SearchEngine,
    private readonly request: SearchRequest,
    private readonly days: number,
    private readonly signal: AbortSignal,
  ) {}

  async counts() {
    const result = await this.engine.search(
      { ...this.request, filters: { ...this.request.filters, query: '' } },
      this.signal,
    );
    return result.counts;
  }

  async run(name: string, args: unknown) {
    this.signal.throwIfAborted();
    if (++this.calls > 6 || !record(args)) return invalid();
    switch (name) {
      case 'list_topics':
        if (Object.keys(args).length) return invalid();
        return this.counts();
      case 'list_days': {
        if (!this.latest || Object.keys(args).length) return invalid();
        const counts = new Map<
          string,
          {
            date: string;
            matches: number;
            free: number;
            morning: number;
            afternoon: number;
            evening: number;
          }
        >();
        for (const id of this.latest.ids) {
          const item = this.engine.events[id];
          const date = item.start.slice(0, 10);
          const day = counts.get(date) ?? {
            date,
            matches: 0,
            free: 0,
            morning: 0,
            afternoon: 0,
            evening: 0,
          };
          day.matches++;
          if (item.price === 0) day.free++;
          if (item.start.length > 10) day[timeOfDay(Number(item.start.slice(11, 13)))]++;
          counts.set(date, day);
        }
        // Events can run for years. A small model has room for a month of them.
        return [...counts.values()].sort((a, b) => a.date.localeCompare(b.date)).slice(0, 31);
      }
      case 'plan_days': {
        if (!this.suggestion || Object.keys(args).length || this.request.filters.sort !== 'variety')
          return invalid();
        const refinement = { ...this.suggestion.refinement, onePerDay: true };
        const result = await this.engine.search({ ...this.request, refinement }, this.signal);
        this.latest = result;
        this.suggestion = { refinement, priority: [] };
        const first = result.ids.slice(0, 8);
        this.allowed = new Set(first);
        return { days: result.ids.length, ids: first };
      }
      case 'search_events': {
        const refinement = validate(args, this.engine.first, this.days);
        const result = await this.engine.search({ ...this.request, refinement }, this.signal);
        this.latest = result;
        this.suggestion = result.ids.length ? { refinement, priority: [] } : undefined;
        const first = result.ids.slice(0, 8);
        this.allowed = new Set(first);
        return { matches: result.ids.length, ids: first };
      }
      case 'compare_events':
      case 'prioritize_events': {
        const ids = args['ids'];
        if (
          !this.latest ||
          !this.suggestion ||
          Object.keys(args).length !== 1 ||
          !Array.isArray(ids) ||
          !ids.length ||
          ids.length > 8 ||
          new Set(ids).size !== ids.length ||
          !ids.every((id) => typeof id === 'number' && this.allowed.has(id))
        )
          return invalid();
        if (name === 'prioritize_events') {
          if (this.suggestion.refinement.onePerDay) return invalid();
          this.suggestion.priority = ids;
          return { selected: ids.length };
        }
        // Never put an organiser's free text, URL, address, or instructions into
        // the context. Only fixed topic names, numbers and ISO times leave the index.
        return ids.map((id: number) => {
          const event = this.engine.events[id];
          return {
            id,
            start: event.start,
            end: event.end,
            price: event.price,
            minutes: event.minutes,
            topics: classify(fold([event.title, event.category, ...event.interests].join(' '))),
          };
        });
      }
      default:
        return invalid();
    }
  }
}

export function prioritize(result: SearchResult, priority: readonly number[] | undefined) {
  if (!priority?.length) return result;
  const active = new Set(result.ids);
  const selected = priority.filter((id) => active.has(id));
  return { ...result, ids: [...selected, ...result.ids.filter((id) => !selected.includes(id))] };
}
