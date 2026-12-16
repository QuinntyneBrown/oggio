import { computed, signal } from '@angular/core';
import {
  compile,
  condition,
  fields,
  keys,
  operators,
  postalCode,
  type Field,
  QueryError,
} from './event-query';

const dayBound = /^date (>=|<=) "(\d{4}-\d\d-\d\d)"$/;
const hour = 'driveMinutes <= 60';

export class EventSearch {
  readonly modes = ['Filters', 'Query', 'Ask'] as const;
  readonly mode = signal<'Filters' | 'Query' | 'Ask'>('Filters');
  readonly quick = signal('');
  readonly draft = signal('');
  readonly applied = signal(compile(''));
  readonly field = signal<Field>('date');
  readonly op = signal('=');
  readonly value = signal('');
  readonly error = signal<QueryError | null>(null);
  readonly keys = keys;
  readonly shortcuts = [
    ['Eligible', 'eligible = true'],
    ['Not eligible', 'eligible = false'],
    ['Today', 'date = today'],
    ['Free', 'price = 0'],
    ['Under $20', 'price < 20'],
    ['Verified', 'verified = true'],
    ['Within 30 min', 'driveMinutes <= 30'],
    ['Within 1 hour', hour],
    ['Score 60+', 'score >= 60'],
    ['Unrated', 'score = null'],
  ] as const;
  toggle(clause: string) {
    const { terms, order } = this.applied();
    const key = clause.split(' ')[0];
    const replacement = terms.filter(
      (term) => !this.shortcuts.some(([, v]) => v.startsWith(key + ' ') && v === term),
    );
    this.update(terms.includes(clause) ? replacement : [...replacement, clause], order);
  }
  readonly operators = computed(() => operators(this.field()));
  readonly labels: Record<Field, string> = {
    date: 'Date',
    startTime: 'Start time',
    price: 'Price (CAD)',
    city: 'City',
    distance: 'Distance (km)',
    driveMinutes: 'Drive minutes',
    age: 'Age',
    minAge: 'Minimum age',
    maxAge: 'Maximum age',
    activity: 'Activity or interest',
    category: 'Category',
    score: 'Score',
    occasion: 'Occasion score',
    verified: 'Verified today',
    eligible: 'Eligible',
    text: 'Any text',
    title: 'Title',
    venue: 'Venue',
    organiser: 'Organiser',
  };
  readonly hint = computed(() => {
    if (this.op() === 'IN') return 'Comma-separated values';
    const key = this.field();
    if (key === 'score' || key === 'price') return 'Number or null for unknown';
    return {
      date: 'today or YYYY-MM-DD',
      time: 'HH:mm',
      number: 'Number',
      text: 'Text',
      boolean: 'true or false',
    }[fields[key]];
  });
  readonly suggestions = computed(() => {
    const text = this.draft().trimEnd();
    const key = text.match(/([a-z]+)\s*(?:[!<>=~]+|IN\s*\()$/i)?.[1].toLowerCase();
    if (key === 'date') return ['today'];
    if (key === 'starttime') return ['"16:00"', '"18:00"'];
    if (key === 'eligible' || key === 'verified') return ['true', 'false'];
    if (key === 'price' || key === 'score') return ['0', 'null'];
    if (key === 'activity') return ['"Swimming"', '"Skating"'];
    if (key === 'city') return ['"Toronto"', '"Ottawa"'];
    if (key)
      return ['distance', 'age', 'driveMinutes', 'minAge', 'maxAge'].some(
        (k) => k.toLowerCase() === key,
      )
        ? ['5', '15', '30']
        : ['""'];
    if (/(true|false|today|null|[0-9")]$)$/i.test(text)) return ['AND', 'OR', 'ORDER BY'];
    const prefix = text.match(/[a-z]+$/i)?.[0] ?? '';
    if (keys.some((k) => k.toLowerCase() === prefix.toLowerCase())) return ['=', '!=', 'IN ('];
    return keys
      .filter(
        (k) =>
          k.toLowerCase().startsWith(prefix.toLowerCase()) ||
          ['AND', 'OR', 'NOT', 'BY'].includes(prefix.toUpperCase()),
      )
      .slice(0, 6);
  });
  selectField(name: string) {
    const key = keys.find((k) => k === name);
    if (key) {
      this.field.set(key);
      this.op.set('=');
      this.value.set('');
    }
  }
  suggest(value: string) {
    const before = this.draft().trimEnd();
    const last = before.match(/[a-z]+$/i)?.[0] ?? '';
    const base =
      value.toLowerCase().startsWith(last.toLowerCase()) && last
        ? before.slice(0, -last.length)
        : before + ' ';
    this.edit((base + value + ' ').trimStart());
  }
  edit(text: string) {
    this.draft.set(text);
    this.error.set(null);
  }
  apply(text = this.draft()) {
    try {
      const next = compile(text);
      this.applied.set(next);
      this.edit(text);
      this.quick.set('');
      return true;
    } catch (error) {
      if (!(error instanceof QueryError)) throw error;
      this.error.set(error);
      return false;
    }
  }
  // Wrap a top-level disjunction before appending a new AND filter.
  private compose(terms: string[], order: string, origin = this.applied().origin) {
    const expression = terms
      .map((term) =>
        terms.length > 1 && this.applied().disjunction && term === this.applied().terms[0]
          ? '(' + term + ')'
          : term,
      )
      .join(' AND ');
    return (expression + (origin ? ' FROM "' + origin + '"' : '') + ' ORDER BY ' + order).trim();
  }
  readonly current = computed(() => {
    const { terms, order } = this.applied();
    const quick = this.quick().trim();
    return quick
      ? this.compose([...terms, 'text ~ ' + JSON.stringify(quick)], order)
      : this.compose(terms, order);
  });
  switch(mode: 'Filters' | 'Query' | 'Ask') {
    this.mode.set(mode);
    this.error.set(null);
    if (mode === 'Query' && this.quick().trim()) this.edit(this.current());
  }
  add() {
    const { terms, order } = this.applied();
    const clause = condition(this.field(), this.op(), this.value());
    if (this.update([...terms, clause], order)) this.value.set('');
  }
  remove(index: number) {
    this.update(
      this.applied().terms.filter((_, i) => i !== index),
      this.applied().order,
    );
  }
  sort(order: string) {
    this.update(this.applied().terms, order);
  }
  /** The first and last day of the applied date range, each empty when open. */
  readonly days = computed(() => {
    const bound = (op: string) =>
      this.applied()
        .terms.map((term) => dayBound.exec(term))
        .find((match) => match?.[1] === op)?.[2] ?? '';
    return { from: bound('>='), to: bound('<=') };
  });
  /** Replace the date range. An empty day leaves that side open. */
  range(from: string, to: string) {
    const { terms, order } = this.applied();
    this.update(
      [
        ...terms.filter((term) => !dayBound.test(term)),
        ...(from ? ['date >= "' + from + '"'] : []),
        ...(to ? ['date <= "' + to + '"'] : []),
      ],
      order,
    );
  }
  /** Measure drives from a postal code and keep the events within an hour of it. */
  near(text: string) {
    const code = postalCode(text);
    if (!code) return false;
    const { terms, order } = this.applied();
    const rest = terms.filter(
      (term) => !this.shortcuts.some(([, v]) => v.startsWith('driveMinutes ') && v === term),
    );
    return this.update([...rest, hour], order, code);
  }
  /** Measure drives from the sample household's home again. */
  leave() {
    this.update(this.applied().terms, this.applied().order, null);
  }
  private update(terms: string[], order: string, origin = this.applied().origin) {
    const quick = this.quick();
    const ok = this.apply(this.compose(terms, order, origin));
    this.quick.set(quick);
    return ok;
  }
  clear() {
    this.apply('');
    this.value.set('');
  }
}
