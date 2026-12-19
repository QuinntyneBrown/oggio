import { compile } from './event-query';
import { datePresets, eventOrders, times } from './event-search';

/** An area as the Events list names it: its name, other names, and the cities its events are in (L2-405). */
export interface PlainArea {
  name: string;
  also: string[];
  cities: string[];
}

/** What the words are read against: today in Toronto and the names the loaded events use. */
export interface PlainContext {
  today: string;
  areas: PlainArea[];
  cities: string[];
  activities: string[];
  categories: string[];
}

/** A query written from plain words, what the words were read as, and the words left out. */
export interface Written {
  query: string;
  read: string[];
  unused: string[];
}

// Words that say what is wanted without narrowing it.
const filler = new Set(
  (
    'a an the and or of in at on to for from with by near around within during between ' +
    'write make build create give show find get list search look looking want need please me us i we my our ' +
    'query queries event events thing things something stuff activity activities happening that are is be ' +
    'which what where when any all some there going do can could would like happen happens on offer only ' +
    'kids kid children child family families everyone people'
  ).split(' '),
);
const negations = new Set(['not', 'no', 'without', 'except', 'excluding']);
const weekdays = ['sunday', 'monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday'];
const numbers: Record<string, number> = { seven: 7, thirty: 30 };

/** Lower case with the accents taken off, split into words; "$20" and "4:30" stay whole. */
function words(text: string) {
  return text
    .normalize('NFD')
    .replace(/\p{M}/gu, '')
    .toLowerCase()
    .split(/[^a-z0-9$:]+/)
    .filter(Boolean);
}
const said = (iso: string, weekday = true) =>
  new Date(iso + 'T00:00:00Z').toLocaleDateString('en-GB', {
    ...(weekday ? { weekday: 'long' } : {}),
    day: 'numeric',
    month: 'long',
    timeZone: 'UTC',
  });
const plusDays = (iso: string, add: number) => {
  const date = new Date(iso + 'T00:00:00Z');
  date.setUTCDate(date.getUTCDate() + add);
  return date.toISOString().slice(0, 10);
};
const quote = (values: string[]) => '(' + values.map((v) => JSON.stringify(v)).join(', ') + ')';

/** "4", "4pm", "4:30 pm", "noon": a 24-hour time and how many words it took. */
function clock(list: string[], at: number): { time: string; length: number } | null {
  if (list[at] === 'noon' || list[at] === 'midday') return { time: '12:00', length: 1 };
  const match = /^(\d{1,2})(?::(\d\d))?(am|pm)?$/.exec(list[at] ?? '');
  if (!match) return null;
  let length = 1;
  let half = match[3];
  if (!half && /^(am|pm)$/.test(list[at + 1] ?? '')) {
    half = list[at + 1];
    length = 2;
  }
  let hour = Number(match[1]);
  const minute = match[2] ?? '00';
  if (hour > 23 || Number(minute) > 59) return null;
  // A bare small number after "after" or "before" means the afternoon, as people say "after 4".
  if (half === 'pm' || (!half && hour >= 1 && hour <= 7)) hour = hour === 12 ? 12 : hour + 12;
  if (half === 'am' && hour === 12) hour = 0;
  return { time: String(hour).padStart(2, '0') + ':' + minute, length };
}

/** "$20", "20 dollars", "20$": an amount and how many words it took. */
function money(list: string[], at: number): { amount: number; length: number } | null {
  const match = /^\$?(\d+)\$?$/.exec(list[at] ?? '');
  if (!match) return null;
  const dollars = /^(dollars?|bucks|cad)$/.test(list[at + 1] ?? '');
  if (!list[at].includes('$') && !dollars) return null;
  return { amount: Number(match[1]), length: dollars ? 2 : 1 };
}

/**
 * Writes a query of the Events language from plain words (L2-405). It runs in the browser and calls
 * nothing: days count from today, and a region becomes the cities its events are in. Null when no
 * word narrows the search. The caller checks the result with the query validator.
 */
export function writeQuery(text: string, context: PlainContext): Written | null {
  const list = words(text);
  const presets = datePresets(context.today);
  const preset = (label: string) => presets.find((item) => item.label === label)!;

  // Names that events use, longest first, so "Greater Toronto" wins over "Toronto".
  type Name = { words: string[]; take: () => void };
  const cities: string[] = [];
  const left: string[] = [];
  const kinds = { activity: [] as string[], category: [] as string[] };
  const shunned = { city: [] as string[], activity: [] as string[], category: [] as string[] };
  let negate = false;
  const named = (field: 'city' | 'activity' | 'category', value: string) => {
    const into = negate ? shunned[field] : field === 'city' ? cities : kinds[field];
    if (!into.includes(value)) into.push(value);
  };
  const read: string[] = [];
  const names: Name[] = [];
  for (const area of context.areas)
    for (const name of [area.name, ...area.also])
      names.push({
        words: words(name),
        take: () => {
          area.cities.forEach((city) => named('city', city));
          read.push(
            `${name}: ${area.cities.length} ${area.cities.length === 1 ? 'city' : 'cities'} with events.`,
          );
        },
      });
  for (const city of context.cities)
    names.push({ words: words(city), take: () => named('city', city) });
  for (const name of context.activities)
    names.push({ words: words(name), take: () => named('activity', name) });
  for (const name of context.categories)
    names.push({ words: words(name), take: () => named('category', name) });
  names.sort((a, b) => b.words.length - a.words.length);
  const matches = (name: string[], at: number) =>
    name.length > 0 &&
    name.every((word, n) => {
      const said = list[at + n];
      if (said === word) return true;
      // The last word may be plural: "museums", "classes".
      return n === name.length - 1 && (said === word + 's' || said === word + 'es');
    });

  let dates: { from: string; to: string; label: string } | null = null;
  const timeTerms: string[] = [];
  const prices: string[] = [];
  const ages: string[] = [];
  let verified = false;
  let order = '';

  const day = (label: string, from: string, to = from) => (dates = { from, to, label });
  const after = (op: '>=' | '<', at: number) => {
    const found = clock(list, at);
    if (!found) return 0;
    timeTerms.push(`startTime ${op} "${found.time}"`);
    return found.length;
  };

  for (let at = 0; at < list.length;) {
    const word = list[at];
    const next = list[at + 1];
    const step = (): number => {
      // Days, counted from today in Toronto.
      if (word === 'today') {
        day('Today', context.today);
        return 1;
      }
      if (word === 'tonight') {
        day('Today', context.today);
        timeTerms.push(times.Evening);
        return 1;
      }
      if (word === 'tomorrow') {
        const { from } = preset('Tomorrow');
        day('Tomorrow', from);
        return 1;
      }
      if (word === 'weekend' || ((word === 'this' || word === 'the') && next === 'weekend')) {
        const { from, to } = preset('This weekend');
        day('This weekend', from, to);
        return word === 'weekend' ? 1 : 2;
      }
      if ((word === 'next' || word === 'this') && (next === 'week' || next === 'month')) {
        const { from, to } = preset(next === 'week' ? 'Next 7 days' : 'Next 30 days');
        day(next === 'week' ? 'The next 7 days' : 'The next 30 days', from, to);
        return 2;
      }
      if (word === 'next' && list[at + 2] === 'days') {
        const count = numbers[next] ?? Number(next);
        if (Number.isInteger(count) && count > 0 && count <= 366) {
          day(`The next ${count} days`, context.today, plusDays(context.today, count - 1));
          return 3;
        }
      }
      const weekday = weekdays.indexOf(word.replace(/s$/, ''));
      if (weekday >= 0) {
        const today = new Date(context.today + 'T00:00:00Z').getUTCDay();
        const on = plusDays(context.today, (weekday - today + 7) % 7);
        day(weekdays[weekday][0].toUpperCase() + weekdays[weekday].slice(1), on);
        return 1;
      }
      // Times of day.
      if (word === 'morning' || word === 'mornings') {
        timeTerms.push(times.Morning);
        return 1;
      }
      if (word === 'afternoon' || word === 'afternoons') {
        timeTerms.push(times.Afternoon);
        return 1;
      }
      if (word === 'evening' || word === 'evenings' || word === 'night') {
        timeTerms.push(times.Evening);
        return 1;
      }
      if (word === 'after' || word === 'from') {
        const length = after('>=', at + 1);
        if (length) return length + 1;
      }
      if (word === 'before' || word === 'until') {
        const length = after('<', at + 1);
        if (length) return length + 1;
      }
      // Prices.
      if (word === 'free') {
        prices.push('price = 0');
        return 1;
      }
      for (const [said, op] of [
        [['under'], '<'],
        [['below'], '<'],
        [['less', 'than'], '<'],
        [['cheaper', 'than'], '<'],
        [['up', 'to'], '<='],
        [['at', 'most'], '<='],
        [['max'], '<='],
        [['maximum'], '<='],
      ] as const) {
        if (!said.every((part, n) => list[at + n] === part)) continue;
        const found = money(list, at + said.length);
        if (found) {
          prices.push(`price ${op} ${found.amount}`);
          return said.length + found.length;
        }
      }
      const amount = money(list, at);
      if (
        amount &&
        list[at + amount.length] === 'or' &&
        /^(less|under)$/.test(list[at + amount.length + 1] ?? '')
      ) {
        prices.push(`price <= ${amount.amount}`);
        return amount.length + 2;
      }
      // Ages.
      const age = /^(\d{1,2})$/.exec(word);
      if (age && /^(years?|yr|yrs|yo)$/.test(next ?? '')) {
        let length = 2;
        if (list[at + length] === 'old' || list[at + length] === 'olds') length++;
        {
          ages.push(`age = ${Number(age[1])}`);
          return length;
        }
      }
      if (/^(age|ages|aged)$/.test(word) && /^\d{1,2}$/.test(next ?? '')) {
        ages.push(`age = ${Number(next)}`);
        return 2;
      }
      if (
        word === 'adults' ||
        word === 'adult' ||
        (word === 'grown' && /^ups?$/.test(next ?? ''))
      ) {
        ages.push('minAge >= 18');
        return word === 'grown' ? 2 : 1;
      }
      if (word === 'toddlers' || word === 'toddler') {
        ages.push('age = 2');
        return 1;
      }
      if (word === 'verified') {
        verified = true;
        return 1;
      }
      // Order.
      for (const [said, by] of [
        [['cheapest'], 'price ASC'],
        [['lowest', 'price'], 'price ASC'],
        [['most', 'expensive'], 'price DESC'],
        [['highest', 'price'], 'price DESC'],
        [['best', 'rated'], 'score DESC'],
        [['top', 'rated'], 'score DESC'],
        [['highest', 'rated'], 'score DESC'],
        [['highest', 'score'], 'score DESC'],
        [['best'], 'score DESC'],
        [['soonest'], 'startTime ASC'],
        [['earliest'], 'startTime ASC'],
        [['latest'], 'startTime DESC'],
      ] as const) {
        if (!said.every((part, n) => list[at + n] === part)) continue;
        order = by;
        const first = list[at + said.length] === 'first' ? 1 : 0;
        return said.length + first;
      }
      // Places, activities and categories the events have.
      for (const name of names)
        if (matches(name.words, at)) {
          name.take();
          return name.words.length;
        }
      return 0;
    };
    const taken = step();
    if (taken) {
      negate = false;
      at += taken;
      continue;
    }
    if (negations.has(word)) negate = true;
    else if (!filler.has(word)) left.push(word);
    at++;
  }

  const terms: string[] = [];
  if (dates) {
    const { from, to, label } = dates as { from: string; to: string; label: string };
    terms.push(`date >= "${from}"`, `date <= "${to}"`);
    const weekday = weekdays.includes(label.toLowerCase());
    read.unshift(
      from === to
        ? `${label} is ${said(from, !weekday)}.`
        : `${label} ${label.startsWith('The') ? 'are' : 'is'} ${said(from)} to ${said(to)}.`,
    );
  }
  // Several parts of the day are any one of them.
  if (timeTerms.length)
    terms.push(timeTerms.length > 1 ? '(' + timeTerms.join(' OR ') + ')' : timeTerms[0]);
  if (cities.length) terms.push('city IN ' + quote(cities));
  terms.push(...new Set(prices), ...new Set(ages));
  if (verified) terms.push('verified = true');
  if (kinds.activity.length) terms.push('activity IN ' + quote(kinds.activity));
  if (kinds.category.length) terms.push('category IN ' + quote(kinds.category));
  for (const field of ['city', 'activity', 'category'] as const)
    if (shunned[field].length) terms.push(`NOT ${field} IN ` + quote(shunned[field]));
  if (!terms.length && !order) return null;
  // The order on its own is a search of every event, so it is still a query.
  const sorted = order && eventOrders.some(([by]) => by === order) ? ' ORDER BY ' + order : '';
  return { query: (terms.join(' AND ') + sorted).trim(), read, unused: [...new Set(left)] };
}

// The field a condition is on, `NOT` aside. A bracketed group has none.
const fieldOf = (term: string) => /^(?:NOT\s+)?([a-z]+)/i.exec(term)?.[1].toLowerCase();
// Whether the query names its own order, outside any quoted value.
const ordered = (text: string) => /\bORDER\s+BY\b/i.test(text.replace(/"(?:[^"\\]|\\.)*"/g, '""'));

/**
 * Add the conditions written from plain words to the query the editor already has (L2-405
 * criterion 7). A field the words name replaces that field's conditions. The query's other
 * conditions, its FROM and its order stay, unless the words name an order.
 */
export function refine(start: string, written: string): string {
  const from = compile(start);
  const next = compile(written);
  const grouped = (query: typeof from) =>
    query.disjunction ? query.terms.map((term) => '(' + term + ')') : query.terms;
  const named = new Set(next.disjunction ? [] : next.terms.map(fieldOf).filter(Boolean));
  const kept = from.disjunction
    ? grouped(from)
    : from.terms.filter((term) => !named.has(fieldOf(term)));
  const terms = [...kept, ...grouped(next).filter((term) => !kept.includes(term))];
  const order = ordered(written) ? next.order : ordered(start) ? from.order : '';
  return (
    terms.join(' AND ') +
    (from.origin ? ' FROM "' + from.origin + '"' : '') +
    (order ? ' ORDER BY ' + order : '')
  ).trim();
}
