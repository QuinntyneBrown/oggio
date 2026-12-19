import type { TagChoice } from '@oggio/components';
import { computed, signal } from '@angular/core';
import {
  compile,
  condition,
  fields,
  keys,
  operators,
  postalCode,
  type Field,
  type SearchScope,
  householdFields,
  QueryError,
} from './event-query';
import type { PickedEvent } from './carousels-api';
import type { QueryWords } from './query-words';

const dayBound = /^date (>=|<=) "(\d{4}-\d\d-\d\d)"$/;
const hour = 'driveMinutes <= 60';

/** The parts of a day Filters offers, as the query writes them. */
export const times = {
  Morning: 'startTime < "12:00"',
  Afternoon: '(startTime >= "12:00" AND startTime < "17:00")',
  Evening: 'startTime >= "17:00"',
} as const;
export type Time = keyof typeof times;
const timeNames = Object.keys(times) as Time[];
/** Every choice of times, with the one term that stands for it. */
const timeTerms = [1, 2, 3, 4, 5, 6, 7].map((bits) => {
  const names = timeNames.filter((_, index) => bits & (1 << index));
  const term = names.map((name) => times[name]).join(' OR ');
  return { names, term: names.length > 1 ? '(' + term + ')' : term };
});

/** The fields Filters offers as a list to tick. */
export type ListField = 'activity' | 'category' | 'city' | 'venue' | 'organiser';
const listed =
  /^(activity|category|city|venue|organiser)\s*(?:=\s*("(?:[^"\\]|\\.)*")|IN\s*\((.*)\))$/is;
function listedValues(term: string) {
  const match = listed.exec(term);
  if (!match) return null;
  try {
    const values: unknown = JSON.parse('[' + (match[2] ?? match[3]) + ']');
    if (!Array.isArray(values) || values.some((value) => typeof value !== 'string')) return null;
    return { field: match[1].toLowerCase() as ListField, values: values as string[] };
  } catch {
    // Such as `IN (null)`, which the list cannot show. It stays a condition of its own.
    return null;
  }
}

/** A condition the Tags filter wrote: must-have tags, any of several, or tags to leave out (L2-394). */
const tagOne = /^tag\s*=\s*("(?:[^"\\]|\\.)*")$/i;
const tagAny = /^tag\s+IN\s*\((.*)\)$/is;
const tagNot = /^NOT\s+tag\s*(?:=\s*("(?:[^"\\]|\\.)*")|IN\s*\((.*)\))$/is;
function tagTerm(term: string): { kind: 'must' | 'any' | 'not'; tags: string[] } | null {
  const [one, any, not] = [tagOne.exec(term), tagAny.exec(term), tagNot.exec(term)];
  const list = one?.[1] ?? any?.[1] ?? not?.[1] ?? not?.[2];
  if (list === undefined) return null;
  try {
    const tags: unknown = JSON.parse('[' + list + ']');
    // `tag = null` and the like stay conditions of their own.
    if (!Array.isArray(tags) || !tags.length || tags.some((tag) => typeof tag !== 'string'))
      return null;
    return { kind: not ? 'not' : any && tags.length > 1 ? 'any' : 'must', tags: tags as string[] };
  } catch {
    return null;
  }
}

/** The one condition "Hide similar" owns: titles to leave out (L2-404). */
const titlesOut = /^NOT\s+title\s+IN\s*\((.*)\)$/is;
function hiddenIn(term: string) {
  const list = titlesOut.exec(term)?.[1];
  if (list === undefined) return null;
  try {
    const titles: unknown = JSON.parse('[' + list + ']');
    if (!Array.isArray(titles) || !titles.length || titles.some((t) => typeof t !== 'string'))
      return null;
    return titles as string[];
  } catch {
    return null;
  }
}

const day = (from: string, add: number) => {
  const date = new Date(from + 'T00:00:00Z');
  date.setUTCDate(date.getUTCDate() + add);
  return date.toISOString().slice(0, 10);
};
/** The days each choice under Date covers, counted from today. */
export function datePresets(today: string) {
  const weekday = new Date(today + 'T00:00:00Z').getUTCDay();
  // On a Sunday the weekend is already under way, so it is today alone.
  const saturday = weekday === 0 ? today : day(today, 6 - weekday);
  return [
    { label: 'Any date', from: '', to: '' },
    { label: 'Today', from: today, to: today },
    { label: 'Tomorrow', from: day(today, 1), to: day(today, 1) },
    { label: 'This weekend', from: saturday, to: weekday === 0 ? today : day(saturday, 1) },
    { label: 'Next 7 days', from: today, to: day(today, 6) },
    { label: 'Next 30 days', from: today, to: day(today, 29) },
  ];
}

/** One removable criterion: what it says, and the search without it. */
export interface Chip {
  label: string;
  /** What a screen reader hears when the label is cut short. */
  name?: string;
  remove: () => void;
}

export const eventOrders = [
  ['startTime ASC', 'Soonest first'],
  ['startTime DESC', 'Latest first'],
  ['score DESC', 'Highest score'],
  ['price ASC', 'Lowest price'],
  ['price DESC', 'Highest price'],
  ['occasion DESC', 'Most memorable'],
  ['driveMinutes ASC', 'Shortest drive'],
  ['title ASC', 'Title A–Z'],
] as const;

export class EventSearch {
  readonly keys: Field[];
  constructor(
    readonly scope: Exclude<SearchScope, 'collection'> = 'picker',
    readonly quick = signal(''),
  ) {
    this.keys = scope === 'events' ? keys.filter((key) => !householdFields.includes(key)) : keys;
  }
  readonly validate = (text: string) => compile(text, this.scope);

  readonly modes = ['Filters', 'Query', 'Ask'] as const;
  readonly mode = signal<'Filters' | 'Query' | 'Ask'>('Filters');
  readonly draft = signal('');
  /** The plain words typed in Ask, kept while the editor switches to Query and back. */
  readonly asked = signal('');
  readonly applied = signal(compile(''));
  readonly field = signal<Field>('date');
  readonly op = signal('=');
  readonly value = signal('');
  readonly error = signal<QueryError | null>(null);
  /** Today in Toronto, as the server checked it. */
  readonly today = signal('');
  /** Swap the criteria one filter wrote for its new ones. An empty clause is left out. */
  private swap(owned: (term: string) => boolean, ...clauses: string[]) {
    const { terms, order } = this.applied();
    // A changed filter keeps its place, so the others do not move under the pointer.
    const found = terms.findIndex(owned);
    const next = terms.filter((term) => !owned(term));
    next.splice(found < 0 ? next.length : found, 0, ...clauses.filter((clause) => clause));
    return this.update(next, order);
  }
  has(clause: string) {
    return this.applied().terms.includes(clause);
  }
  /** `Today` follows the day a saved search is used. The other choices are written as dates. */
  setDates(from: string, to: string) {
    if (from && from === to && from === this.today())
      this.swap((term) => dayBound.test(term) || term === 'date = today', 'date = today');
    else this.range(from, to);
  }
  onDates(from: string, to: string) {
    const days = this.days();
    const today = this.has('date = today');
    if (from && from === to && from === this.today() && today) return true;
    return !today && days.from === from && days.to === to;
  }
  /** Turn one criterion on, or off again. */
  toggle(clause: string) {
    this.swap((term) => term === clause, this.has(clause) ? '' : clause);
  }
  /** The number after `field op`, or null when no criterion sets it. */
  limit(field: Field, op: '<=' | '>=') {
    const lead = field + ' ' + op + ' ';
    const term = this.applied().terms.find(
      (text) => text.startsWith(lead) && /^\d+$/.test(text.slice(lead.length)),
    );
    return term ? Number(term.slice(lead.length)) : null;
  }
  setLimit(field: Field, op: '<=' | '>=', value: number | null) {
    const own = new RegExp('^' + field + ' ' + op + ' \\d+$');
    this.swap((term) => own.test(term), value === null ? '' : field + ' ' + op + ' ' + value);
  }
  /** `true`, `false` or an empty string for every event. */
  readonly eligible = computed(
    () =>
      this.applied()
        .terms.find((term) => /^eligible = (true|false)$/.test(term))
        ?.slice(11) ?? '',
  );
  setEligible(value: string) {
    this.swap((term) => /^eligible = /.test(term), value && 'eligible = ' + value);
  }
  /** Free and the price limits take each other's place. */
  readonly price = computed(() => (this.has('price = 0') ? 0 : this.limit('price', '<=')));
  setPrice(value: number | null) {
    this.swap(
      (term) => term === 'price = 0' || /^price <= \d+$/.test(term),
      value === null ? '' : value ? 'price <= ' + value : 'price = 0',
    );
  }
  setScore(value: number | null) {
    this.swap(
      (term) => term === 'score = null' || /^score >= \d+$/.test(term),
      value === null ? '' : 'score >= ' + value,
    );
  }
  unrated() {
    const on = this.has('score = null');
    this.swap((term) => /^score (>= \d+|= null)$/.test(term), on ? '' : 'score = null');
  }
  readonly times = computed<readonly Time[]>(
    () => timeTerms.find(({ term }) => this.has(term))?.names ?? [],
  );
  setTimes(names: readonly Time[]) {
    const wanted = timeNames.filter((name) => names.includes(name));
    this.swap(
      (text) => timeTerms.some(({ term }) => term === text),
      timeTerms.find((choice) => choice.names.join() === wanted.join())?.term ?? '',
    );
  }
  toggleTime(name: Time) {
    const on = this.times();
    this.setTimes(on.includes(name) ? on.filter((item) => item !== name) : [...on, name]);
  }
  /** The titles "Hide similar" leaves out of the list (L2-404). */
  readonly hiddenTitles = computed(() =>
    this.applied().terms.flatMap((term) => hiddenIn(term) ?? []),
  );
  /** Leave these titles out too, in the one condition that holds them all (L2-404 criterion 6). */
  hideTitles(titles: string[]) {
    const known = new Set(this.hiddenTitles().map((title) => title.toLowerCase()));
    return this.setHiddenTitles([
      ...this.hiddenTitles(),
      ...titles.filter((title) => !known.has(title.toLowerCase())),
    ]);
  }
  /** Leave out exactly these titles. None removes the condition. */
  setHiddenTitles(all: string[]) {
    return this.swap(
      (term) => !!hiddenIn(term),
      all.length ? 'NOT ' + condition('title', 'IN', all) : '',
    );
  }
  /** What the Tags filter shows: the tag conditions of the query (L2-394 criterion 7). */
  readonly tagChoice = computed<TagChoice>(() => {
    const found = this.applied().terms.flatMap((term) => tagTerm(term) ?? []);
    const any = found.filter((term) => term.kind === 'any');
    const must = found.filter((term) => term.kind === 'must').flatMap((term) => term.tags);
    // "Any of them" is one IN condition alone. Anything else reads as all of them.
    const anyOf = any.length === 1 && !must.length;
    return {
      must: anyOf ? any[0].tags : must,
      not: found.filter((term) => term.kind === 'not').flatMap((term) => term.tags),
      match: anyOf ? 'any' : 'all',
    };
  });
  private ownsTag(term: string) {
    const found = tagTerm(term);
    if (!found) return false;
    // A second IN condition beside other tag conditions was typed by hand. It stays as it is.
    return found.kind !== 'any' || this.tagChoice().match === 'any';
  }
  setTags({ must, not, match }: TagChoice) {
    this.swap(
      (term) => this.ownsTag(term),
      ...(match === 'any' && must.length > 1
        ? [condition('tag', 'IN', must)]
        : must.map((tag) => condition('tag', '=', tag))),
      not.length ? 'NOT ' + condition('tag', 'IN', not) : '',
    );
  }
  /** The ticked values of a list, as the query spells them. */
  picked(field: ListField) {
    return this.applied().terms.flatMap((term) => {
      const list = listedValues(term);
      return list?.field === field ? list.values : [];
    });
  }
  pick(field: ListField, values: string[]) {
    this.swap(
      (term) => listedValues(term)?.field === field,
      values.length ? condition(field, 'IN', values) : '',
    );
  }
  toggleValue(field: ListField, value: string) {
    const on = this.picked(field);
    const rest = on.filter((item) => item.toLowerCase() !== value.toLowerCase());
    this.pick(field, rest.length < on.length ? rest : [...on, value]);
  }
  /** What the search would find with one list left open, to count its choices. */
  without(field: ListField) {
    const { terms } = this.applied();
    const rest = terms.filter((term) => listedValues(term)?.field !== field);
    return rest.length === terms.length ? this.applied() : this.validate(rest.join(' AND '));
  }
  /** The criteria in use, in plain words where a filter wrote them. */
  readonly chips = computed<Chip[]>(() => {
    const { terms } = this.applied();
    const chips: Chip[] = [];
    const drop = (label: string, ...gone: string[]) =>
      chips.push({ label, remove: () => this.swap((term) => gone.includes(term)) });
    const { from, to } = this.days();
    const dates = terms.filter((term) => dayBound.test(term));
    const ages = terms.filter((term) => /^(maxAge >=|minAge <=) \d+$/.test(term));
    const [old, young] = [this.limit('maxAge', '>='), this.limit('minAge', '<=')];
    for (const term of terms) {
      const list = listedValues(term);
      const count = /\d+$/.exec(term)?.[0] ?? '';
      const time = timeTerms.find((choice) => choice.term === term);
      if (dates.includes(term)) {
        if (term === dates[0]) drop(this.dateLabel(from, to), ...dates);
      } else if (ages.includes(term)) {
        if (term === ages[0])
          drop(
            old !== null && young !== null
              ? `Ages ${old}–${young}`
              : old !== null
                ? `Ages ${old} and up`
                : `Ages up to ${young}`,
            ...ages,
          );
      } else if (tagTerm(term) && this.ownsTag(term)) {
        const { kind, tags } = tagTerm(term)!;
        const choice = this.tagChoice();
        const rest = (from: string[]) => from.filter((tag) => !tags.includes(tag));
        chips.push({
          label: (kind === 'not' ? 'Not tagged: ' : 'Tag: ') + tags.join(' or '),
          remove: () =>
            this.setTags(
              kind === 'not'
                ? { ...choice, not: rest(choice.not) }
                : { ...choice, must: rest(choice.must) },
            ),
        });
      } else if (hiddenIn(term)) {
        const titles = hiddenIn(term)!;
        chips.push({
          label:
            'Not ' +
            titles.slice(0, 2).join(', ') +
            (titles.length > 2 ? ' +' + (titles.length - 2) : ''),
          name: 'Not ' + titles.join(', '),
          remove: () => this.swap((own) => own === term),
        });
      } else if (list)
        for (const value of list.values)
          chips.push({ label: value, remove: () => this.toggleValue(list.field, value) });
      else if (time) drop(time.names.join(', '), term);
      else if (term === 'eligible = true') drop('Eligible', term);
      else if (term === 'eligible = false') drop('Not eligible', term);
      else if (term === 'date = today') drop('Today', term);
      else if (term === 'price = 0') drop('Free', term);
      else if (term === 'score = null') drop('Not rated yet', term);
      else if (term === 'verified = true') drop('Verified today', term);
      else if (/^price <= \d+$/.test(term)) drop(`Up to $${count}`, term);
      else if (/^score >= \d+$/.test(term)) drop(`Score ${count}+`, term);
      else if (/^driveMinutes <= \d+$/.test(term)) drop(`Up to ${count} min away`, term);
      else drop(term, term);
    }
    return chips;
  });
  private dateLabel(from: string, to: string) {
    const preset =
      this.today() &&
      datePresets(this.today()).find((item) => item.from === from && item.to === to);
    if (preset) return preset.label;
    const said = (iso: string) =>
      new Date(iso + 'T00:00:00Z').toLocaleDateString('en-GB', {
        day: 'numeric',
        month: 'short',
        timeZone: 'UTC',
      });
    if (from && to) return from === to ? said(from) : `${said(from)} – ${said(to)}`;
    return from ? `From ${said(from)}` : `Until ${said(to)}`;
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
    tag: 'Tag',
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
  selectField(name: string) {
    const key = this.keys.find((k) => k === name);
    if (key) {
      this.field.set(key);
      this.op.set('=');
      this.value.set('');
    }
  }
  /** What the query field colours and suggests. Names come from the events that are loaded. */
  words(events: PickedEvent[], activities?: string[]): QueryWords {
    const named = (read: (event: PickedEvent) => string | string[] | null | undefined) =>
      [...new Set(events.flatMap((event) => read(event) ?? []))]
        .filter(Boolean)
        .sort((a, b) => a.localeCompare(b))
        .map((name) => JSON.stringify(name));
    const values: Partial<Record<Field, () => string[]>> = {
      date: () => ['today'],
      startTime: () => ['"09:00"', '"12:00"', '"17:00"'],
      city: () => named((event) => event.facts?.city),
      venue: () => named((event) => event.venue),
      organiser: () => named((event) => event.facts?.organiser),
      activity: () =>
        activities?.map((name) => JSON.stringify(name)) ?? named((event) => event.facts?.activity),
      category: () => [...named((event) => event.facts?.category), 'null'],
      tag: () => [...named((event) => event.facts?.tags), 'null'],
      price: () => ['0', '10', '20', 'null'],
      score: () => ['60', '85', 'null'],
      driveMinutes: () => ['15', '30', '60'],
      distance: () => ['5', '15', '30'],
      age: () => ['2', '5', '8', '12'],
      verified: () => ['true', 'false'],
      eligible: () => ['true', 'false'],
    };
    return {
      fields: new Map(this.keys.map((key) => [key, this.labels[key]])),
      keywords: [
        'AND',
        'OR',
        'NOT',
        ...(this.scope === 'picker' ? ['FROM'] : []),
        'ORDER',
        'BY',
        'ASC',
        'DESC',
      ],
      operators: (key) => operators(key as Field).map((op) => (op === 'IN' ? 'IN (' : op)),
      values: (key) => values[key as Field]?.() ?? [],
      after: ['AND', 'OR', 'ORDER BY'],
    };
  }
  edit(text: string) {
    this.draft.set(text);
    this.error.set(null);
  }
  apply(text = this.draft(), keepQuick = false) {
    try {
      const next = this.validate(text);
      this.applied.set(next);
      this.edit(text);
      if (!keepQuick) this.quick.set('');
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
    if (this.scope === 'picker' && mode === 'Query' && this.quick().trim())
      this.edit(this.current());
  }
  add() {
    const { terms, order } = this.applied();
    const clause = condition(
      this.field(),
      this.op(),
      this.op() === 'IN' ? this.value().split(',') : this.value(),
    );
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
        ...terms.filter((term) => !dayBound.test(term) && term !== 'date = today'),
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
    const rest = terms.filter((term) => !/^driveMinutes <= \d+$/.test(term));
    return this.update([...rest, hour], order, code);
  }
  /** Measure drives from the sample household's home again. */
  leave() {
    this.update(this.applied().terms, this.applied().order, null);
  }
  private update(terms: string[], order: string, origin = this.applied().origin) {
    return this.applyFilter(this.compose(terms, order, origin));
  }
  /** Filters change the expression beside the free-text search. A saved query replaces both. */
  applyFilter(text: string) {
    return this.apply(text, true);
  }
  clear() {
    if (this.scope === 'events') this.applyFilter('');
    else this.apply('');
    this.value.set('');
  }
}
