import { QueryError } from './event-query';
import type { QueryWords } from './query-words';

export const datasets = {
  Sources: {
    text: 'id name host region format status result reason skip zone',
    number: 'upcoming upcoming7d upcoming30d failures health added updated rejected seconds',
    date: 'lastAttempt lastSuccess nextDue',
  },
  Runs: {
    text: 'id job trigger scope status',
    number: 'total progress checked added updated failed upcoming uniqueChecked',
    date: 'queuedAt startedAt endedAt',
  },
  SourceRuns: {
    text: 'run source host status reason',
    number: 'checked added updated removed unchanged rejected duplicates requests bytes',
    date: 'startedAt endedAt nextDue',
  },
};
export type Dataset = keyof typeof datasets;
type Scalar = string | number | null;
export type Row = Record<string, Scalar>;
export type Result = { row: Row; members?: Row[] };
type Predicate = (row: Row) => boolean;
export const examples = [
  'Runs | where job = "Discovery" AND startedAt >= ago(7d) AND status IN ("Failed", "Partial") | order by startedAt DESC',
  'Sources | where region = "Greater Toronto" AND (upcoming30d = 0 OR lastSuccess IS NULL) | order by failures DESC',
  'SourceRuns | where startedAt >= ago(30d) AND host ~ "library" | summarize checked = sum(checked), added = sum(added), attempts = count() by source, bin(startedAt, 1d) | order by added DESC',
];
export function glossary(dataset: Dataset) {
  return new Map(
    Object.entries(datasets[dataset]).flatMap(([type, keys]) =>
      keys.split(' ').map((key) => [key, type] as const),
    ),
  );
}
/** What each field holds, beside its name in the suggestions. */
const hints: Record<string, string> = {
  id: 'Short name',
  name: 'Name',
  host: 'Website',
  region: 'Region',
  format: 'How it is read',
  status: 'Status',
  result: 'How the last run ended',
  reason: 'Why it failed',
  skip: 'Why a run would leave it out',
  zone: 'Time zone',
  upcoming: 'Live events',
  upcoming7d: 'Events in the next 7 days',
  upcoming30d: 'Events in the next 30 days',
  failures: 'Failures in a row',
  health: '% of reads that worked in 30 days',
  seconds: 'How long the last run took',
  lastAttempt: 'When it last ran',
  lastSuccess: 'When it last worked',
  nextDue: 'When it runs next',
  job: 'Kind of run',
  trigger: 'What started it',
  scope: 'What it covered',
  total: 'Sources in the run',
  progress: 'Sources finished',
  uniqueChecked: 'Events checked, each counted once',
  queuedAt: 'When it was asked for',
  startedAt: 'When it started',
  endedAt: 'When it ended',
  run: 'Run',
  source: 'Source',
  checked: 'Events checked',
  added: 'New events',
  updated: 'Changed events',
  removed: 'Events no longer listed',
  unchanged: 'Events that stayed the same',
  rejected: 'Events turned away',
  duplicates: 'Events listed twice',
  requests: 'Pages read',
  bytes: 'Bytes read',
  failed: 'Sources that failed',
};
/** What the query field colours and suggests. Values come from the rows that are loaded. */
export function jobWords(dataset: Dataset, rows: Row[]): QueryWords {
  const types = glossary(dataset);
  return {
    fields: new Map([...types.keys()].map((key) => [key, hints[key] ?? ''])),
    keywords: [
      ...Object.keys(datasets),
      ...['AND', 'OR', 'NOT', 'ORDER', 'BY', 'ASC', 'DESC'],
      ...['where', 'summarize', 'count', 'sum', 'bin', 'ago'],
    ],
    operators: (key) => [
      '=',
      '!=',
      ...(types.get(key) === 'text' ? ['~'] : ['<', '<=', '>', '>=']),
      'IN (',
      'IS NULL',
      'IS NOT NULL',
    ],
    values: (key) =>
      types.get(key) === 'date'
        ? ['ago(1d)', 'ago(7d)', 'ago(30d)']
        : [...new Set(rows.map((row) => row[key]).filter((value) => value != null))]
            .sort((a, b) =>
              typeof a === 'number' && typeof b === 'number'
                ? a - b
                : String(a).localeCompare(String(b)),
            )
            .map((value) => JSON.stringify(value)),
    after: ['AND', 'OR', '| order by'],
    starts: Object.keys(datasets),
    steps: ['where', 'order by', 'summarize'],
  };
}

const day = 86400000;
export function compileJobs(text: string, now = Date.now()) {
  if (text.length > 2000) throw new QueryError('Shorten to 2,000 characters.', 2000);
  const tokens = [
    ...text.matchAll(
      /"(?:[^"\\]|\\.)*"|\d{4}-\d\d-\d\d(?:T\d\d:\d\d(?::\d\d(?:\.\d+)?)?(?:Z|[+-]\d\d:\d\d))?|\d+[dh]|\d+(?:\.\d+)?|[a-zA-Z]\w*|[!<>]=|\S/g,
    ),
  ];
  let cursor = 0;
  const word = () => tokens[cursor]?.[0] ?? '';
  function fail(message: string): never {
    throw new QueryError(message, tokens[cursor]?.index ?? text.length);
  }
  if (tokens.length > 250) fail('Use at most 250 tokens.');
  function take(key: string) {
    if (word().toLowerCase() !== key.toLowerCase()) return false;
    cursor++;
    return true;
  }
  function need(key: string) {
    if (!take(key)) fail('Expected ' + key + '.');
  }
  const dataset =
    (Object.keys(datasets) as Dataset[]).find((t) => take(t)) ??
    fail('Start with Sources, Runs or SourceRuns.');
  const fields = glossary(dataset);
  function field(available = fields) {
    return (
      [...available.keys()].find((k) => take(k)) ??
      fail('Choose a field such as ' + available.keys().next().value + '.')
    );
  }
  function duration() {
    const part = word();
    if (!/^[1-9]\d*[dh]$/.test(part)) fail('Use a window such as 7d or 12h.');
    const ms = (Number(part.slice(0, -1)) * day) / (part.endsWith('h') ? 24 : 1);
    if (ms > 90 * day) fail('Use at most 90 days.');
    cursor++;
    return ms;
  }
  function value(type: string): string | number {
    const token = word();
    if (type === 'date' && take('ago')) {
      need('(');
      const n = duration();
      need(')');
      return now - n;
    }
    if (type === 'number') {
      if (!/^\d+(?:\.\d+)?$/.test(token) || !Number.isFinite(+token))
        fail('Use a non-negative number.');
      cursor++;
      return +token;
    }
    let v = token;
    if (token.startsWith('"')) {
      try {
        v = JSON.parse(token);
      } catch {
        fail('Check the double quotes.');
      }
    } else if (type === 'text') fail('Put text in double quotes.');
    if (type === 'date') {
      const time = Date.parse(v);
      if (
        !/^\d{4}-\d\d-\d\d(?:T\d\d:\d\d(?::\d\d(?:\.\d+)?)?(?:Z|[+-]\d\d:\d\d))?$/.test(v) ||
        !Number.isFinite(time) ||
        new Date(v.slice(0, 10)).toISOString().slice(0, 10) !== v.slice(0, 10)
      )
        fail('Use an ISO timestamp or ago(7d).');
      cursor++;
      return time;
    }
    cursor++;
    return v.toLowerCase();
  }
  function atom(depth: number): Predicate {
    if (depth > 12) fail('Limit nesting to 12 levels.');
    if (take('NOT')) {
      const inner = atom(depth + 1);
      return (r) => !inner(r);
    }
    if (take('(')) {
      const inner = expression(depth + 1);
      need(')');
      return inner;
    }
    const available = aggregates.size ? outputs : fields;
    const key = field(available),
      type = available.get(key)!;
    if (take('IS')) {
      const negate = take('NOT');
      need('NULL');
      return (r) => (r[key] == null) !== negate;
    }
    const op = word().toUpperCase();
    if (!['=', '!=', 'IN', ...(type === 'text' ? ['~'] : ['<', '<=', '>', '>='])].includes(op))
      fail('Check the operator. Try = or IS NULL.');
    cursor++;
    const values: (string | number)[] = [];
    if (op === 'IN') {
      need('(');
      do {
        values.push(value(type));
      } while (take(','));
      need(')');
    } else values.push(value(type));
    return (r) => {
      const raw = r[key];
      if (raw == null) return false;
      const actual =
        type === 'date'
          ? Date.parse(String(raw))
          : typeof raw === 'string'
            ? raw.toLowerCase()
            : raw;
      const expected = values[0];
      switch (op) {
        case '~':
          return String(actual).includes(String(expected));
        case '!=':
          return actual !== expected;
        case '>':
          return actual > expected;
        case '>=':
          return actual >= expected;
        case '<':
          return actual < expected;
        case '<=':
          return actual <= expected;
        default:
          return values.includes(actual);
      }
    };
  }
  function expression(depth: number): Predicate {
    const alternatives: Predicate[][] = [];
    do {
      const terms = [atom(depth)];
      while (take('AND')) terms.push(atom(depth));
      alternatives.push(terms);
    } while (take('OR'));
    return (r) => alternatives.some((terms) => terms.every((test) => test(r)));
  }
  const tests: Predicate[] = [];
  const groupTests: Predicate[] = [];
  const terms: string[] = [];
  let summary = '';
  const aggregates = new Map<string, (members: Row[]) => Scalar>();
  const groups = new Map<string, (r: Row) => Scalar>();
  const outputs = new Map<string, string>();
  let order = '',
    desc = false;
  while (take('|')) {
    if (order) fail('Place order by last.');
    if (take('where')) {
      const start = tokens[cursor]?.index;
      (aggregates.size ? groupTests : tests).push(expression(0));
      const clause = text.slice(start, tokens[cursor]?.index).trim();
      if (aggregates.size) summary += ' | where ' + clause;
      else terms.push(clause);
    } else if (!aggregates.size && take('summarize')) {
      const start = tokens[cursor - 1].index;
      do {
        const alias = word();
        if (!/^[a-zA-Z]\w{0,39}$/.test(alias) || outputs.has(alias) || alias in Object.prototype)
          fail('Choose a unique result name.');
        outputs.set(alias, 'number');
        cursor++;
        need('=');
        if (take('count')) {
          need('(');
          need(')');
          aggregates.set(alias, (rows) => rows.length);
        } else {
          need('sum');
          need('(');
          const key = field();
          if (fields.get(key) !== 'number') fail('Sum a numeric field.');
          need(')');
          aggregates.set(alias, (rows) => {
            const values = rows
              .map((r) => r[key])
              .filter((v): v is number => typeof v === 'number');
            return values.length ? values.reduce((a, b) => a + b, 0) : null;
          });
        }
      } while (take(','));
      if (take('by'))
        do {
          const bin = take('bin');
          if (bin) need('(');
          const key = field();
          if (outputs.has(key)) fail('Choose another group name.');
          outputs.set(key, fields.get(key)!);
          if (bin) {
            if (fields.get(key) !== 'date') fail('Bin a timestamp.');
            need(',');
            const size = duration();
            need(')');
            groups.set(key, (r) =>
              r[key] == null
                ? null
                : new Date(Math.floor(Date.parse(String(r[key])) / size) * size).toISOString(),
            );
          } else groups.set(key, (r) => r[key]);
        } while (take(','));
      summary = text.slice(start, tokens[cursor]?.index).trim();
    } else {
      need('order');
      need('by');
      order = field(aggregates.size ? outputs : fields);
      desc = take('DESC');
      if (!desc) take('ASC');
    }
  }
  if (word()) fail('Use | where, | summarize or | order by.');
  function run(input: Row[]): Result[] {
    const rows = input.filter((row) => tests.every((test) => test(row)));
    let results: Result[];
    if (aggregates.size) {
      const buckets = new Map<string, Result>();
      for (const item of rows) {
        const row = Object.fromEntries([...groups].map(([k, fn]) => [k, fn(item)]));
        const key = JSON.stringify(row);
        if (!buckets.has(key)) buckets.set(key, { row, members: [] });
        buckets.get(key)!.members!.push(item);
      }
      results = [...buckets.values()];
      for (const bucket of results)
        for (const [key, fn] of aggregates) bucket.row[key] = fn(bucket.members!);
      results = results.filter((bucket) => groupTests.every((test) => test(bucket.row)));
    } else results = rows.map((row) => ({ row }));
    if (order) {
      const date = (aggregates.size ? outputs : fields).get(order) === 'date';
      const read = (r: Result) =>
        date && r.row[order] != null ? Date.parse(String(r.row[order])) : r.row[order];
      results.sort((a, b) => {
        const x = read(a),
          y = read(b);
        return x == null
          ? y == null
            ? 0
            : 1
          : y == null
            ? -1
            : (x < y ? -1 : x > y ? 1 : 0) * (desc ? -1 : 1);
      });
    }
    return results;
  }
  return {
    dataset,
    run,
    terms,
    summary,
    order,
    desc,
    aggregated: !!aggregates.size,
    columns: [...outputs.keys()],
  };
}
