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
  /** The tags in use on the loaded events, as stored (L2-405 criterion 6). */
  tags?: string[];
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
// Words that say the name beside them is a tag (L2-405 criterion 6).
const tagWords = new Set(['tag', 'tags', 'tagged', 'labelled', 'labeled']);
// Filler that can also start a name, so it does not end a run of words that ask for a tag.
const nameWords = new Set(
  'kids kid children child family families everyone people activity activities'.split(' '),
);
const joins = (word: string | undefined) =>
  word === undefined || (filler.has(word) && !nameWords.has(word)) || negations.has(word);

/** How many letters to add, drop, change or swap to turn one word into the other. */
function distance(a: string, b: string) {
  let before: number[] = [];
  let row = Array.from({ length: b.length + 1 }, (_, n) => n);
  for (let i = 1; i <= a.length; i++) {
    const next = [i];
    for (let j = 1; j <= b.length; j++) {
      const same = a[i - 1] === b[j - 1];
      next[j] = Math.min(row[j] + 1, next[j - 1] + 1, row[j - 1] + (same ? 0 : 1));
      if (i > 1 && j > 1 && a[i - 1] === b[j - 2] && a[i - 2] === b[j - 1])
        next[j] = Math.min(next[j], before[j - 2] + 1);
    }
    before = row;
    row = next;
  }
  return row[b.length];
}
/** The spelling mistakes passed over: more for a longer name, and more beside the word "tag". */
const slack = (length: number, cue: boolean) =>
  cue
    ? length < 3
      ? 0
      : length < 6
        ? 1
        : length < 12
          ? 2
          : 3
    : length < 5
      ? 0
      : length < 10
        ? 1
        : 2;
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
 * nothing: days count from today, and a region becomes the cities its events are in. A tag in use is found
 * past a small spelling mistake. Null when no word narrows the search. The caller checks the result with the query validator.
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

  // Tags in use (criteria 6 and 7). A tag is compared with its spaces closed up, so "dayout" is "day out".
  const tags = (context.tags ?? [])
    .map((tag) => ({ tag, words: words(tag), joined: words(tag).join('') }))
    .filter((tag) => tag.joined);
  const widest = Math.max(0, ...tags.map((tag) => tag.words.length)) + 1;
  const wanted: string[] = [];
  const unwanted: string[] = [];
  /** The closest tag to `count` words from `at`, when it is close enough. */
  const tagIn = (at: number, count: number, cue: boolean) => {
    const said = list.slice(at, at + count);
    if (said.length < count) return null;
    const joined = said.join('');
    let best: { tag: string; off: number } | null = null;
    for (const { tag, words: own, joined: name } of tags) {
      // A word that joins or negates is not part of a name, unless the tag starts or ends with it.
      if (joins(said[0]) && said[0] !== own[0]) continue;
      if (count > 1 && joins(said[count - 1]) && said[count - 1] !== own[own.length - 1]) continue;
      const plural = count === 1 && (joined === name + 's' || joined === name + 'es');
      const off = plural ? 0 : distance(joined, name);
      // One word with no "tag" beside it has to be the tag itself.
      const most = cue || count > 1 ? slack(name.length, cue) : 0;
      if (off <= most && (!best || off < best.off)) best = { tag, off };
    }
    return best && { ...best, said: said.join(' ') };
  };
  const tagged = (found: { tag: string; said: string }) => {
    const into = negate ? unwanted : wanted;
    if (!into.includes(found.tag)) into.push(found.tag);
    if (words(found.tag).join(' ') !== found.said)
      read.push(`“${found.said}” is read as the tag “${found.tag}”.`);
  };
  // "X tag", "tagged X": the word "tag" settles what the words beside it are, before anything else reads them.
  const spans = new Map<number, { length: number; found: { tag: string; said: string } }>();
  const held = new Set<number>();
  const blocked = new Set<number>();
  const free = (from: number, to: number) => {
    for (let n = from; n < to; n++) if (held.has(n) || tagWords.has(list[n])) return false;
    return from >= 0 && to <= list.length;
  };
  const hold = (from: number, length: number, found: { tag: string; said: string }) => {
    spans.set(from, { length, found });
    for (let n = from; n < from + length; n++) held.add(n);
  };
  const closest = (starts: (count: number) => number) => {
    let best: { at: number; count: number; tag: string; said: string; off: number } | null = null;
    for (let count = widest; count >= 1; count--) {
      const at = starts(count);
      if (!free(at, at + count)) continue;
      const found = tagIn(at, count, true);
      if (found && (!best || found.off < best.off)) best = { at, count, ...found };
    }
    return best;
  };
  list.forEach((word, cue) => {
    if (!tagWords.has(word) || held.has(cue)) return;
    const before = closest((count) => cue - count);
    if (before) return hold(before.at, cue + 1 - before.at, before);
    // "tagged as X", "the tag X": one joining word may stand between.
    const between = list[cue + 1];
    const skip = between === 'as' || (joins(between) && !negations.has(between)) ? 1 : 0;
    const after = closest(() => cue + 1 + skip) ?? (skip ? closest(() => cue + 1) : null);
    if (after) return hold(cue, after.at + after.count - cue, after);
    // No tag is close enough: the words that asked for one make no other condition (criterion 7).
    const ahead = word !== 'tag' && word !== 'tags' ? 1 : joins(list[cue - 1]) ? 1 : -1;
    blocked.add(cue);
    for (
      let n = cue + ahead, taken = 0;
      taken < 3 && free(n, n + 1) && !joins(list[n]);
      n += ahead
    ) {
      blocked.add(n);
      taken++;
    }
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
      const span = spans.get(at);
      if (span) {
        tagged(span.found);
        return span.length;
      }
      // A tag of several words wins over a shorter name inside it: "Family Day Out" over "Family".
      const other = names.find((name) => matches(name.words, at))?.words.length ?? 0;
      for (let count = widest; count > Math.max(1, other); count--) {
        const found = free(at, at + count) && tagIn(at, count, false);
        if (found) {
          tagged(found);
          return count;
        }
      }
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
      const found = tagIn(at, 1, false);
      if (found) {
        tagged(found);
        return 1;
      }
      return 0;
    };
    if (blocked.has(at)) {
      left.push(word);
      at++;
      continue;
    }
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
  // As the Tags filter writes them, so Filters reads the query back (L2-394 criterion 7).
  for (const tag of wanted) terms.push('tag = ' + JSON.stringify(tag));
  for (const field of ['city', 'activity', 'category'] as const)
    if (shunned[field].length) terms.push(`NOT ${field} IN ` + quote(shunned[field]));
  if (unwanted.length) terms.push('NOT tag IN ' + quote(unwanted));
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
 * criterion 9). A field the words name replaces that field's conditions. The query's other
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
