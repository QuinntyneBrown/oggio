import { occasionScores } from '@oggio/api';
import type { PickedEvent } from './carousels-api';

export const fields = {
  text: 'text',
  title: 'text',
  venue: 'text',
  organiser: 'text',
  date: 'date',
  startTime: 'time',
  city: 'text',
  distance: 'number',
  driveMinutes: 'number',
  age: 'number',
  minAge: 'number',
  maxAge: 'number',
  activity: 'text',
  category: 'text',
  tag: 'text',
  price: 'number',
  score: 'number',
  occasion: 'number',
  verified: 'boolean',
  eligible: 'boolean',
} as const;
export type Field = keyof typeof fields;
export const keys = Object.keys(fields) as Field[];
export function operators(key: Field) {
  const common = ['=', '!=', 'IN'];
  switch (fields[key]) {
    case 'text':
      return [...common, '~'];
    case 'boolean':
      return common;
    default:
      return [...common, '<', '<=', '>', '>='];
  }
}
export function condition(key: Field, op: string, value: string | string[]) {
  const format = (s: string) => {
    const v = s.trim();
    if (
      v === 'null' ||
      fields[key] === 'number' ||
      fields[key] === 'boolean' ||
      (key === 'date' && v === 'today')
    )
      return v;
    return JSON.stringify(v);
  };
  return (
    key +
    ' ' +
    op +
    ' ' +
    (Array.isArray(value) ? '(' + value.map(format).join(', ') + ')' : format(value))
  );
}

type Scalar = string | number | boolean | null;
type Eligible = (event: PickedEvent) => boolean;
type Predicate = (event: PickedEvent, eligible: Eligible) => boolean;

// How big an occasion each loaded event is. Rarity counts sessions across the whole list,
// so the scores are worked out once for each list the server returns.
let scored: PickedEvent[] | undefined;
let occasions = new WeakMap<PickedEvent, number>();
function score(items: PickedEvent[]) {
  if (items === scored) return;
  const scores = occasionScores(
    items.map((item) => ({
      title: item.title,
      category: item.facts?.category ?? null,
      interests: item.facts?.activity ?? [],
      price: item.facts?.price ?? null,
    })),
  );
  occasions = new WeakMap(items.map((item, index) => [item, scores[index]]));
  scored = items;
}
/** A postal area or a full code, as the server reads it. */
export function postalCode(text: string) {
  const code = text.replace(/\s/g, '').toUpperCase();
  if (!/^[A-Z]\d[A-Z](\d[A-Z]\d)?$/.test(code)) return null;
  return code.length > 3 ? code.slice(0, 3) + ' ' + code.slice(3) : code;
}
/**
 * Where drives start: a postal area or code, or an address, which is read by the full postal code it
 * holds. Oggio looks up no addresses, so an address without its code is not a place it can find.
 */
export function originCode(text: string) {
  const found = text.match(/[A-Za-z]\d[A-Za-z]\s?\d[A-Za-z]\d/g);
  return postalCode(text) ?? (found ? postalCode(found[found.length - 1]) : null);
}
function read(item: PickedEvent, key: Field, eligible: Eligible): Scalar | string[] {
  const f = item.facts;
  switch (key) {
    case 'eligible':
      return eligible(item);
    case 'text':
      return [item.title, item.venue, f?.organiser ?? ''];
    case 'title':
    case 'venue':
    case 'score':
      return item[key];
    case 'occasion':
      return occasions.get(item) ?? null;
    case 'age':
      return f?.minAge ?? null;
    case 'tag':
      return f?.tags ?? [];
    default:
      return f?.[key] ?? null;
  }
}
function lower(v: Scalar) {
  return typeof v === 'string' ? v.toLowerCase() : v;
}
function comparison(key: Field, op: string, values: Scalar[]): Predicate {
  const negate = op === '!=';
  return (item, eligible) => {
    const field = read(item, key, eligible);
    if (field === null && !values.includes(null)) return false;
    const test = (raw: Scalar) => {
      const actual = lower(raw);
      return values.some((v) => {
        const expected = key === 'date' && v === 'today' ? item.facts?.checkedAt.slice(0, 10) : v;
        if (expected === undefined) return false;
        if (actual === null || expected === null) return actual === expected;
        const upper = key === 'age' ? (item.facts?.maxAge ?? actual) : actual;
        switch (op) {
          case '~':
            return String(actual).includes(String(expected));
          case '<':
            return actual < expected;
          case '<=':
            return actual <= expected;
          case '>':
            return upper > expected;
          case '>=':
            return upper >= expected;
          default:
            return key === 'age' ? actual <= expected && upper >= expected : actual === expected;
        }
      });
    };
    // An item with no tags has none to compare, so only a test for null finds it.
    if (key === 'tag' && Array.isArray(field) && !field.length)
      return negate !== values.includes(null);
    return negate !== (Array.isArray(field) ? field.some(test) : test(field));
  };
}

export class QueryError extends Error {
  constructor(
    message: string,
    readonly offset: number,
  ) {
    super(message + ' (column ' + (offset + 1) + ')');
  }
}

// Recursive descent over a bounded token stream. Each production returns a predicate,
// never executable source. Preserve top-level AND terms as independently removable chips.
// A collection is the same for every family, so its rule reads public facts only (L2-328). The server
// reads it again in CollectionRule.cs, and both are tested with one table of rules.
export type SearchScope = 'picker' | 'collection' | 'events';
export const householdFields = ['eligible', 'distance', 'driveMinutes', 'FROM'];

export function compile(text: string, scope: SearchScope = 'picker') {
  if (text.length > 2000) throw new QueryError('Shorten the query to 2,000 characters.', 2000);
  const tokens = [
    ...text.matchAll(
      /"(?:[^"\\]|\\.)*"|\d{4}-\d\d-\d\d|\d\d:\d\d|\d+(?:\.\d+)?|[a-zA-Z]+|[!<>]=|\S/g,
    ),
  ];
  let cursor = 0;
  let ranked = false;
  const word = () => tokens[cursor]?.[0] ?? '';
  const at = () => tokens[cursor]?.index ?? text.length;
  function fail(message: string): never {
    throw new QueryError(message, at());
  }
  function take(value: string) {
    if (word().toUpperCase() !== value) return false;
    cursor++;
    return true;
  }
  function shared(name: string) {
    if (scope === 'picker') return;
    if (scope === 'collection' && name === 'occasion')
      fail('occasion is worked out on each device, so a collection can’t use it.');
    if (householdFields.includes(name) && scope === 'events')
      fail(name + ' needs a household. Use an event field such as price.');
    if (householdFields.includes(name))
      fail(name + ' needs a household, so a collection can’t use it.');
  }
  function need(value: string) {
    if (!take(value)) fail('Expected ' + value + '.');
  }
  function field() {
    const key = keys.find((k) => k.toLowerCase() === word().toLowerCase());
    if (!key)
      return fail('Unknown field. Try ' + (word().startsWith('p') ? 'price' : 'title') + '.');
    shared(key);
    cursor++;
    if (key === 'occasion') ranked = true;
    return key;
  }
  function value(key: Field, op: string): Scalar {
    const token = word();
    if (!token) fail('Enter a value for ' + key + '.');
    if (['=', '!=', 'IN'].includes(op) && take('NULL')) return null;
    if (key === 'date' && take('TODAY')) return 'today';
    let v = token;
    if (token.startsWith('"')) {
      try {
        v = JSON.parse(token);
      } catch {
        fail('Check the double quotes.');
      }
    }
    switch (fields[key]) {
      case 'boolean':
        if (!/^(true|false)$/i.test(token)) fail('Use true or false.');
        cursor++;
        return token.toLowerCase() === 'true';
      case 'number': {
        const n = Number(token);
        if (
          !Number.isFinite(n) ||
          n < 0 ||
          (key === 'score' && n > 100) ||
          (!['price', 'distance'].includes(key) && !Number.isInteger(n))
        )
          fail(
            key === 'score'
              ? 'Use a score from 0 to 100.'
              : 'Use a non-negative number for ' + key + '.',
          );
        cursor++;
        return n;
      }
      case 'date': {
        const day = new Date(v + 'T00:00:00Z');
        if (
          !/^\d{4}-\d\d-\d\d$/.test(v) ||
          !Number.isFinite(day.getTime()) ||
          day.toISOString().slice(0, 10) !== v
        )
          fail('Use today or YYYY-MM-DD.');
        break;
      }
      case 'time':
        if (!/^([01]\d|2[0-3]):[0-5]\d$/.test(v)) fail('Use HH:mm, for example "16:00".');
        break;
      case 'text':
        if (!token.startsWith('"') || !v.trim()) fail('Use non-empty text in double quotes.');
    }
    cursor++;
    return lower(v);
  }
  function atom(depth: number): Predicate {
    if (depth > 12) fail('Use at most 12 levels of parentheses or NOT.');
    if (take('NOT')) {
      const inner = atom(depth + 1);
      return (item, eligible) => !inner(item, eligible);
    }
    if (take('(')) {
      const inner = expression(depth + 1);
      need(')');
      return inner;
    }
    const key = field();
    const op = word().toUpperCase();
    if (!operators(key).includes(op))
      fail('Use ' + operators(key).join(', ') + ' with ' + key + '.');
    cursor++;
    const values: Scalar[] = [];
    if (op === 'IN') {
      need('(');
      do {
        values.push(value(key, op));
      } while (take(','));
      need(')');
    } else values.push(value(key, op));
    return comparison(key, op, values);
  }
  let terms: string[] = [];
  let disjunction = false;
  function expression(depth: number): Predicate {
    const groups: Predicate[][] = [];
    const begin = at();
    do {
      const group: Predicate[] = [];
      do {
        const start = at();
        group.push(atom(depth));
        if (!depth) terms.push(text.slice(start, at()).trim());
      } while (take('AND'));
      groups.push(group);
    } while (take('OR'));
    if (!depth && groups.length > 1) {
      disjunction = true;
      terms = [text.slice(begin, at()).trim()];
    }
    return (item, eligible) => groups.some((group) => group.every((test) => test(item, eligible)));
  }
  const matches =
    word() && !['FROM', 'ORDER'].includes(word().toUpperCase()) ? expression(0) : () => true;
  // Drive times and distances start here in place of the sample household's home.
  let origin: string | null = null;
  if (word().toUpperCase() === 'FROM') shared('FROM');
  if (take('FROM')) {
    let code: string | null = null;
    try {
      code = word().startsWith('"') ? originCode(JSON.parse(word())) : null;
    } catch {
      // An unclosed quote is reported as a postal code to correct.
    }
    if (!code)
      fail(
        'Use a postal code, or an address with its postal code, in double quotes, for example "M5V 2T6".',
      );
    origin = code;
    cursor++;
  }
  let sort: Field = 'startTime',
    direction = 1;
  if (take('ORDER')) {
    need('BY');
    sort = field();
    if (take('DESC')) direction = -1;
    else take('ASC');
  }
  if (word())
    fail(scope === 'picker' ? 'Use AND, OR, FROM or ORDER BY.' : 'Use AND, OR or ORDER BY.');
  // Counts beside choices need the matches, without sorting the entire inventory again.
  function filter<T extends PickedEvent>(items: T[], eligible: Eligible) {
    if (ranked) score(items);
    return items.filter((item) => matches(item, eligible));
  }
  function run<T extends PickedEvent>(items: T[], eligible: Eligible) {
    const sortKey = (item: PickedEvent) => {
      if (sort === 'startTime') return item.facts ? item.facts.date + item.facts.startTime : null;
      const v = read(item, sort, eligible);
      return lower(Array.isArray(v) ? v.join(' ') : v);
    };
    return filter(items, eligible)
      .map((item) => ({ item, key: sortKey(item) }))
      .sort((a, b) =>
        a.key === b.key
          ? 0
          : a.key === null
            ? 1
            : b.key === null
              ? -1
              : a.key < b.key
                ? -direction
                : direction,
      )
      .map((entry) => entry.item);
  }
  return {
    text,
    terms,
    disjunction,
    origin,
    order: sort + (direction === 1 ? ' ASC' : ' DESC'),
    filter,
    run,
  };
}
