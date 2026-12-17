import { computed, signal } from '@angular/core';
import { QueryError } from './event-query';
import { compileJobs, datasets, examples, glossary, type Dataset, type Row } from './job-query';

const condition = 'Sources | where ';
/** The whole query for what an admin typed: a condition alone is about sources. */
export function expand(text: string) {
  if (!text.trim()) return 'Sources';
  if (/^\s*(Sources|Runs|SourceRuns)\b/i.test(text)) return text;
  if (/^\s*order by\b/i.test(text)) return 'Sources | ' + text;
  return condition + text.replace(/(?<![|\s])\s+(?=order by \w+( asc| desc)?\s*$)/i, ' | ');
}
/** What the query box holds for it. */
const brief = (query: string) =>
  query === 'Sources' ? '' : query.startsWith(condition) ? query.slice(condition.length) : query;

export class JobSearch {
  readonly modes = ['Filters', 'Ask'];
  /** Which sources the pill over the list lets through. */
  readonly tab = signal('All');
  readonly mode = signal('Filters');
  readonly draft = signal('');
  readonly applied = signal('Sources');
  readonly plan = computed(() => compileJobs(this.applied()));
  readonly dataset = computed(() => this.plan().dataset);
  readonly keys = computed(() => [...glossary(this.dataset()).keys()]);
  readonly page = signal(0);
  readonly error = signal<QueryError | null>(null);
  readonly group = signal<Row[] | null>(null);
  readonly field = signal('status');
  readonly type = computed(() => glossary(this.dataset()).get(this.field()));
  readonly ops = computed(() => [
    '=',
    '!=',
    ...(this.type() === 'text' ? ['~'] : ['<', '>', '>=', '<=']),
    'IS NULL',
    'IS NOT NULL',
  ]);
  readonly examples = examples;
  readonly validate = compileJobs;
  readonly instructions =
    'Return JSON with one query string. Choose one dataset and only its listed fields. ' +
    JSON.stringify(datasets) +
    ' Use | where, AND, OR, NOT, IN, IS NULL, =, ~, >=, ago(7d), quoted text, | summarize, | order by. For sources that failed twice this week use SourceRuns | where status = "Failed" AND startedAt >= ago(7d) | summarize attempts = count() by source | where attempts >= 2 | order by attempts DESC. Examples: ' +
    examples.join('\n');
  current = () => this.applied();
  switch(mode: string) {
    this.mode.set(mode);
  }
  apply(text = this.draft()) {
    const full = expand(text);
    this.draft.set(text);
    try {
      const plan = compileJobs(full);
      this.applied.set(full);
      this.draft.set(brief(full));
      if (!glossary(plan.dataset).has(this.field())) this.field.set('status');
      this.error.set(null);
      this.page.set(0);
      this.group.set(null);
      return true;
    } catch (error) {
      const { message, offset } = error as QueryError;
      this.error.set(new QueryError(message, Math.max(0, offset - full.length + text.length)));
      return false;
    }
  }
  open(dataset: Dataset) {
    this.apply(dataset);
    this.switch('Filters');
  }
  modify(terms = this.plan().terms, order = this.plan().order, desc = this.plan().desc) {
    const plan = this.plan();
    this.apply(
      [
        plan.dataset,
        ...terms.map((t) => 'where ' + t),
        plan.summary,
        order ? 'order by ' + order + (desc ? ' DESC' : ' ASC') : '',
      ]
        .filter(Boolean)
        .join(' | '),
    );
  }
  add(key: string, op: string, value: string) {
    const rhs = op.startsWith('IS')
      ? ''
      : ' ' + (glossary(this.dataset()).get(key) === 'text' ? JSON.stringify(value) : value);
    this.modify([...this.plan().terms, key + ' ' + op + rhs]);
  }
  remove(index: number) {
    this.modify(this.plan().terms.filter((_, i) => i !== index));
  }
  sort(key: string) {
    this.modify(undefined, key, key === this.plan().order && !this.plan().desc);
  }
}
