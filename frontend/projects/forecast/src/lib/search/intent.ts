import { fold, type Topic } from './topics';
import { addDays, datePhrases } from './date-phrases';
export { addDays } from './date-phrases';

const weekdays = ['sunday', 'monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday'];
export const periods = ['morning', 'afternoon', 'evening'] as const;
export type Period = (typeof periods)[number];

export interface SearchFilters {
  query: string;
  day: string;
  period: string;
  topic: string;
  free: boolean;
  near: boolean;
  sort: string;
}

export function emptyFilters(day = ''): SearchFilters {
  return { query: '', day, period: '', topic: '', free: false, near: false, sort: 'variety' };
}

/** Every order offered by "Sort by". Travel time exists only for the household schedule. */
export const sortOrders: { value: string; label: string; household?: boolean }[] = [
  { value: 'variety', label: 'Variety' },
  { value: 'daily', label: 'One per day' },
  { value: 'time', label: 'Soonest' },
  { value: 'near', label: 'Closest', household: true },
  { value: 'price-high', label: 'Price: highest to lowest' },
  { value: 'price-low', label: 'Price: lowest to highest' },
  { value: 'memorable', label: 'Most memorable to casual' },
  { value: 'casual', label: 'Casual to most memorable' },
];

export interface Refinement {
  keywords?: string[];
  topics?: Topic[];
  exclude?: string[];
  date?: string;
  period?: Period;
  withinMinutes?: number;
  free?: boolean;
  onePerDay?: boolean;
}

const stop = new Set(
  'a an and any anything are around at be can could do doing events event find for from fun give go going good have happening i ideas in is it like local look looking me my near nearby of on our outing outings please see showme some something stuff that the there thing things this to us want we what whats where which with would you your available activity activities maybe suggest recommend next other s'.split(
    ' ',
  ),
);

function weekday(day: string) {
  return new Date(day + 'T00:00:00Z').getUTCDay();
}

export function timeOfDay(hour: number): Period {
  return hour < 12 ? 'morning' : hour < 17 ? 'afternoon' : 'evening';
}

export function parseIntent(text: string, first: string, days: 7 | 30 = 30) {
  const alternatives: string[][] = [[]];
  const excluded: string[] = [];
  const dates = new Set<string>();
  const times = new Set<Period>();
  const skipDates = new Set<string>();
  const skipTimes = new Set<Period>();
  const ages = new Set<number>();
  let from = 0;
  let until = 1440;
  let maxPrice: number | undefined;
  let maxMinutes: number | undefined;
  let paid = false;
  let raw = text.toLowerCase().slice(0, 240).replace(/[’']/g, '');
  let onePerDay = false;
  raw = raw.replace(
    /\b(?:(?:one|different|a different)\s+(?:(?:activity|outing|event|thing)\s+)?(?:per|each|every|a)\s+day|(?:each|every)\s+day|daily)\b/g,
    () => {
      onePerDay = true;
      return ' ';
    },
  );
  // Keep explicit age constraints outside the model. All stated ages must fit the same outing.
  const collect = (value: string) => {
    for (const age of value.match(/\d+/g) ?? []) ages.add(Number(age));
    return ' ';
  };
  raw = raw
    .replace(
      /\b(?:aged?|ages)\s*:?\s*\d{1,2}(?:(?:\s*(?:,|&|[-–])\s*|\s+(?:and|to)\s+)\d{1,2})*\b/g,
      collect,
    )
    .replace(
      /\b\d{1,2}(?:(?:\s*[,–&-]\s*|\s+(?:and|to)\s+)\d{1,2})*[ -]?(?:years?[- ]olds?|yrs?[- ]olds?|yo)\b/g,
      collect,
    );
  raw = raw.replace(
    /\b(?:under|within|less than|up to|at most|no more than)\s+(\d{1,3})[ -]?min(?:ute)?s?(?:\s+(?:drive|walk|away))?\b/g,
    (full: string, n: string) => {
      maxMinutes = Math.min(
        maxMinutes ?? Infinity,
        Number(n) - (/^(under|less than)/.test(full) ? 1 : 0),
      );
      return ' ';
    },
  );
  raw = raw.replace(
    /\b(?:under|less than|up to|at most|no more than)\s+\$\s*(\d{1,4}(?:\.\d{1,2})?)/g,
    (full: string, n: string) => {
      const cents = Math.round(Number(n) * 100) - (/^(under|less than)/.test(full) ? 1 : 0);
      maxPrice = Math.min(maxPrice ?? Infinity, cents / 100);
      return ' ';
    },
  );
  raw = raw.replace(
    /\b(after|before|from)\s+(\d{1,2})(?::([0-5]\d))?\s*([ap]\.?m\.?)?\b/g,
    (full: string, kind: string, h: string, m?: string, suffix?: string) => {
      if (Number(h) > 23 || (suffix && (Number(h) === 0 || Number(h) > 12))) return full;
      const hour = suffix ? (Number(h) % 12) + (suffix[0] === 'p' ? 12 : 0) : Number(h);
      const minutes = hour * 60 + Number(m ?? '0');
      if (kind === 'before') until = Math.min(until, minutes);
      else from = Math.max(from, minutes + (kind === 'after' ? 1 : 0));
      return ' ';
    },
  );
  const { words, spans } = datePhrases(raw, first, days);
  raw = words;
  raw = raw.replace(/\b(?:not free|paid only)\b/g, () => {
    paid = true;
    return ' ';
  });
  raw = raw.replace(/\b(?:for free|free|no cost|no charge|without paying)\b/g, () => {
    maxPrice = 0;
    return ' ';
  });
  raw = raw.replace(/\bafter school\b/g, () => {
    from = Math.max(from, 15 * 60);
    return ' ';
  });
  raw = raw
    .replace(/\b(?:other than|except for|anything but|instead of)\b/g, ' except ')
    .replace(/\bstory time\b/g, 'storytime')
    .replace(/\bshow (?:me|us)\b/g, ' ')
    .replace(/\b(?:kid|kids|family)[ -]friendly\b/g, ' family ');
  let negate = false;
  let negateTime = false;
  const firstDay = weekday(first);
  for (const word of fold(raw).split(' ')) {
    if (!word) continue;
    if (
      [
        'except',
        'not',
        'without',
        'avoid',
        'excluding',
        'exclude',
        'skip',
        'no',
        'besides',
      ].includes(word)
    ) {
      negate = true;
      negateTime = true;
      continue;
    }
    if (word === 'but' || word === 'instead') {
      negate = false;
      negateTime = false;
      continue;
    }
    if (word === 'or') {
      if (!negate && alternatives.at(-1)?.length) alternatives.push([]);
      continue;
    }
    const on = negateTime ? skipDates : dates;
    const during = negateTime ? skipTimes : times;
    const span = spans.get(word);
    if (span) {
      for (const date of span) if (!negateTime || date !== 'No matching date') on.add(date);
      continue;
    }
    if (word === 'today' || word === 'tonight') on.add(first);
    if (word === 'tomorrow') on.add(addDays(first, 1));
    if (word === 'tonight') during.add('evening');
    if (word === 'week' || word === 'weekdays') {
      const untilSunday = (7 - firstDay) % 7;
      const start = /\bnext week\b/.test(raw) ? untilSunday + 1 : 0;
      const end = word === 'weekdays' ? days - 1 : start > 0 ? start + 6 : untilSunday;
      for (let i = start; i <= end; i++) {
        const day = (firstDay + i) % 7;
        if (word === 'week' || (day !== 0 && day !== 6)) on.add(addDays(first, i));
      }
      continue;
    }
    if (word === 'weekend' || word === 'weekends') {
      const start = firstDay === 0 ? -1 : 6 - firstDay;
      const next = word === 'weekend' && raw.includes('next weekend') && start <= 0 ? 7 : 0;
      let offset = start + next;
      do {
        if (offset >= 0) on.add(addDays(first, offset));
        if (offset + 1 < days || word === 'weekend') on.add(addDays(first, offset + 1));
        offset += 7;
      } while (word === 'weekends' && offset < days);
      continue;
    }
    if (['today', 'tonight', 'tomorrow'].includes(word)) continue;
    const day = weekdays.findIndex(
      (name) => name === word || name.slice(0, 3) === word || name + 's' === word,
    );
    if (day >= 0) {
      const repeat = word === weekdays[day] + 's';
      let offset = (day - firstDay + 7) % 7;
      if (offset === 0 && raw.includes('next ' + word)) offset += 7;
      do {
        on.add(addDays(first, offset));
        offset += 7;
      } while (repeat && offset < days);
      continue;
    }
    const time = periods.find((value) => value === word || value + 's' === word);
    if (time) {
      during.add(time);
      continue;
    }
    if (stop.has(word)) continue;
    negateTime = false;
    if (negate) excluded.push(word);
    else alternatives[alternatives.length - 1].push(word);
  }
  return {
    onePerDay,
    alternatives: alternatives.filter((group) => group.length),
    excluded,
    dates,
    times,
    skipDates,
    skipTimes,
    from,
    until,
    maxPrice,
    paid,
    maxMinutes,
    ages: [...ages].sort((a, b) => a - b),
  };
}
