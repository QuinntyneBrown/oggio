import { compile, QueryError } from './event-query';

export const ruleHints: Record<string, string> = {
  thisMorning: 'Events starting before noon, earliest first.',
  thisAfternoon: 'Events starting from noon to 4:59 pm, earliest first.',
  thisEvening: 'Events starting at 5 pm or later, earliest first.',
  free: 'Free events, nearest first.',
  closeToHome: 'Events within 15 minutes of home, nearest first.',
  newOnOggio: 'Events first seen in the last 24 hours, newest first.',
  familyFavourites: 'Events with an Oggio score of 85 or more, highest first.',
  thisWeekend:
    'Events on the coming Saturday and Sunday that suit the family. Left out on Sundays.',
};

const templates: Record<
  string,
  { description: string; title: string[]; note?: string; extra?: string }
> = {
  personInterest: {
    description: 'Events that match a person’s interest.',
    title: ['{name}', '{interest}'],
  },
  childrenTogether: {
    description: 'Events suitable for all the children. You can include {ages}.',
    title: ['{children}'],
    extra: '{ages}',
  },
  faith: { description: 'Events for families who shared their faith.', title: ['{faith}'] },
  goodFits: { description: 'The best matches after today’s picks. No placeholders.', title: [] },
  somethingYouSaved: {
    description: 'Events like one the family saved.',
    title: ['{saved}'],
  },
  aNightOut: {
    description: 'Evening events for two adults who booked a sitter in the last 14 days.',
    title: [],
    note: '{when}',
  },
};

export function signalHint(signal: string) {
  const { description, title, note } = templates[signal];
  if (note) return description + ' The note must use ' + note + '.';
  return title.length
    ? description + ' The title must use ' + title.join(' and ') + '.'
    : description;
}

interface Fields {
  kind: string;
  signal: string;
  title: string;
  note: string;
  showFrom: string;
  showUntil: string;
  collections: string[];
  tags?: readonly string[];
  shows?: readonly string[];
  query?: string;
}

/** What a written query can't be read for, with the column it starts at, or null (L2-413 criterion 3). */
export function queryMistake(query: string): QueryError | null {
  if (!query.trim()) return null;
  try {
    compile(query.trim(), 'collection');
    return null;
  } catch (error) {
    if (error instanceof QueryError) return error;
    throw error;
  }
}

export function validateCarousel(fields: Fields) {
  const { kind, signal, note, showFrom, showUntil, collections } = fields;
  const title = fields.title.trim();
  const errors: Partial<
    Record<'title' | 'note' | 'showUntil' | 'collections' | 'tags' | 'query' | 'shows', string>
  > = {};
  const template = kind === 'personal' ? templates[signal] : undefined;
  const allowed = template ? [...template.title, template.note, template.extra] : [];
  const unknown = (text: string) =>
    /[{}]/.test(text.replace(/\{[a-z]+\}/g, (key) => (allowed.includes(key) ? '' : key)));

  if (!title) errors.title = 'Give the carousel a title.';
  else if (title.length > 40) errors.title = 'Use 40 characters or fewer for the title.';
  else if (unknown(title)) errors.title = 'Remove the unrecognised placeholder in the title.';
  else if (template?.title.some((key) => !title.includes(key))) {
    errors.title = 'The title must use ' + template.title.join(' and ') + '.';
  }
  if (note.length > 80) errors.note = 'Use 80 characters or fewer for the note.';
  else if (unknown(note)) errors.note = 'Remove the unrecognised placeholder in the note.';
  else if (template?.note && !note.includes(template.note)) {
    errors.note = 'The note must use ' + template.note + '.';
  }
  if (showFrom && showUntil && showUntil < showFrom) {
    errors.showUntil = '“Show until” must be on or after “Show from”.';
  }
  if (kind === 'collections' && !collections.length)
    errors.collections = 'Choose 1 to 5 published or scheduled collections.';
  if (kind === 'tags') {
    const count = fields.tags?.length ?? 0;
    if (count < 1 || count > 10) errors.tags = 'Choose 1 to 10 tags.';
  }
  if (kind === 'query') {
    const query = fields.query ?? '';
    if (!query.trim()) errors.query = 'Enter a query.';
    else {
      const mistake = queryMistake(query);
      if (mistake) errors.query = mistake.message;
    }
  }
  if ((kind === 'tags' || kind === 'query') && !fields.shows?.length)
    errors.shows = 'Choose at least one of events, films and restaurants.';
  return errors;
}

/** What each kind means, on its card and under the heading of a saved carousel. */
export const kindHints: Record<string, string> = {
  editorial: 'You choose the events and their order. AI can suggest more.',
  automatic: 'A rule fills it from the catalogue every day.',
  personal: 'A template that Oggio fills for each family from their own answers.',
  collections: 'Fills itself from one or more collections',
  tags: 'Fills itself with what carries the tags you choose',
  query: 'Fills itself with what a query finds',
};

export const topUps = [
  { value: 'off', label: 'Off', hint: 'Only the events you choose.' },
  {
    value: 'approve',
    label: 'Suggest events for me to approve',
    hint: 'New events that fit wait here for you to add or skip.',
  },
  {
    value: 'automatic',
    label: 'Add matching events automatically',
    hint: 'Up to 5 a night join the end.',
  },
];
