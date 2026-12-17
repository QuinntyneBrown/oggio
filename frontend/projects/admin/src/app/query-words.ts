/** What a query language is made of: enough to colour a query and to suggest its next word. */
export interface QueryWords {
  /** Each field, with what it holds. */
  fields: ReadonlyMap<string, string>;
  /** Words with a meaning of their own, in any case. */
  keywords: readonly string[];
  operators(field: string): readonly string[];
  /** Values worth offering, as the query spells them. */
  values(field: string): readonly string[];
  /** What may follow a finished condition. */
  after: readonly string[];
  /** Ways to start that are offered once their first letters are typed. */
  starts?: readonly string[];
  /** What may follow a | . */
  steps?: readonly string[];
}
export type PartKind = 'field' | 'op' | 'value' | 'keyword' | 'mark' | 'error' | 'plain';
export interface Part {
  kind: PartKind;
  text: string;
  start: number;
}
export interface Suggestion {
  label: string;
  hint: string;
}

const part =
  /"(?:[^"\\]|\\.)*(?:"|\\?$)|\d{4}-\d\d-\d\d(?:T[\d:.]+(?:Z|[+-]\d\d:\d\d)?)?|\d\d:\d\d|\d+(?:\.\d+)?[dh]?|[a-z]\w*|[!<>]=|\S/gi;
const literal = /^(?:true|false|null|today)$/i;

/** The words of a query and what each one is. It never judges whether the query is right. */
export function parts(text: string, words: QueryWords): Part[] {
  const fields = new Set([...words.fields.keys()].map((name) => name.toLowerCase()));
  // Results that a summary names can be used like fields.
  for (const [, name] of text.matchAll(/([a-z]\w*)\s*=\s*(?:count|sum)\s*\(/gi))
    fields.add(name.toLowerCase());
  const keywords = new Set(words.keywords.map((word) => word.toLowerCase()));
  const known = [...fields, ...keywords, 'true', 'false', 'null', 'today'];
  return [...text.matchAll(part)].map((match) => {
    const [word] = match;
    const lower = word.toLowerCase();
    const kind = (): PartKind => {
      if (/^["\d]/.test(word) || literal.test(word)) return 'value';
      if (/^(?:[!<>]=|[=<>~])$/.test(word) || lower === 'in' || lower === 'is') return 'op';
      if (/^[(),|]$/.test(word)) return 'mark';
      if (keywords.has(lower)) return 'keyword';
      if (fields.has(lower)) return 'field';
      // The last word may still be on its way to being one of these.
      const typing = match.index + word.length === text.length;
      return typing && known.some((name) => name.startsWith(lower)) ? 'plain' : 'error';
    };
    return { kind: kind(), text: word, start: match.index };
  });
}

/** What fits at the caret, and the text it takes the place of. */
export function suggest(text: string, caret: number, words: QueryWords) {
  const all = parts(text, words);
  const closed = (p: Part) => /^"(?:[^"\\]|\\.)*"$/s.test(p.text);
  const current = all.find(
    (p) =>
      /^["\w]/.test(p.text) &&
      p.start < caret &&
      (closed(p) ? caret < p.start + p.text.length : caret <= p.start + p.text.length),
  );
  const from = current?.start ?? caret;
  // An open quote runs to the end of the query, so only what is before the caret is replaced.
  const open = current?.text.startsWith('"') && !closed(current);
  const to = current && !open ? current.start + current.text.length : caret;
  const typed = text.slice(from, caret).toLowerCase().replace(/^"/, '');
  const before = all.filter((p) => p.start + p.text.length <= from);
  const items = next(before, words, typed).filter(({ label }) =>
    label.toLowerCase().replace(/^"/, '').startsWith(typed),
  );
  const done =
    items.length === 1 && items[0].label.toLowerCase() === text.slice(from, to).toLowerCase();
  return { from, to, items: done ? [] : items.slice(0, 7) };
}

function next(before: Part[], words: QueryWords, typed: string): Suggestion[] {
  const plain = (labels: readonly string[]) => labels.map((label) => ({ label, hint: '' }));
  const fields = [...words.fields].map(([label, hint]) => ({ label, hint }));
  const last = before.at(-1);
  if (!last) return [...fields, ...(typed ? plain(words.starts ?? []) : [])];
  const word = last.text.toLowerCase();
  const prior = before.at(-2)?.text.toLowerCase();
  const field = () => {
    const name = before
      .filter((p) => p.kind === 'field')
      .at(-1)
      ?.text.toLowerCase();
    return [...words.fields.keys()].find((key) => key.toLowerCase() === name) ?? '';
  };
  // Inside the brackets of IN only its values fit.
  const bracket = before.map((p) => p.text).lastIndexOf('(');
  const listing =
    before[bracket - 1]?.text.toLowerCase() === 'in' &&
    !before.slice(bracket).some((p) => p.text === ')');
  switch (last.kind) {
    case 'field':
      return plain(prior === 'by' ? ['ASC', 'DESC'] : words.operators(field()));
    case 'op':
      return plain(
        word === 'in' ? ['('] : word === 'is' ? ['NULL', 'NOT NULL'] : words.values(field()),
      );
    case 'value':
      return plain(listing ? [')'] : words.after);
    case 'mark':
      if (listing) return plain(words.values(field()));
      if (word === ')') return plain(words.after);
      if (word === '|') return plain(words.steps ?? []);
      return word === '(' && !['ago', 'bin', 'count', 'sum'].includes(prior ?? '') ? fields : [];
    case 'keyword':
      if (
        before.length === 1 &&
        words.starts?.some((start) => start.toLowerCase().startsWith(word))
      )
        return plain((words.steps ?? []).map((step) => '| ' + step));
      if (word === 'order') return plain(['BY']);
      return ['and', 'or', 'not', 'by', 'where'].includes(word) ? fields : [];
    default:
      return [];
  }
}

/** The query with a suggestion in place, and where the caret goes. */
export function accept(
  text: string,
  { from, to }: { from: number; to: number },
  label: string,
): { text: string; caret: number } {
  const before = text.slice(0, from);
  const gap = /[^\s(]$/.test(before) && label !== ')' ? ' ' : '';
  const rest = text.slice(to).trimStart();
  const space = label.endsWith('(') || /^[),]/.test(rest) ? '' : ' ';
  const start = before + gap + label + space;
  return { text: start + rest, caret: start.length };
}
