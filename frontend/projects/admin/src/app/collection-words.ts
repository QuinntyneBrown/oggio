import type { IconName } from '@oggio/components';
import type {
  CollectionChoice,
  CollectionEvent,
  CollectionRow,
  CollectionSection,
  CollectionWords,
} from './collections-api';
import { compile } from './event-query';
import { scoreTime } from './score-time';

/** Lower case with the accents removed, so a search finds "Été" from "ete". */
export function plain(words: string) {
  return words
    .toLowerCase()
    .normalize('NFD')
    .replace(/\p{Mn}/gu, '');
}

/** The address the server will make from a name (L2-326 criterion 3). */
export function slugFrom(name: string) {
  return plain(name)
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-/, '')
    .slice(0, 60)
    .replace(/-$/, '');
}

/** Why a name cannot be used, or nothing. The server says the same. */
export function nameProblem(name: string) {
  if (!name.trim()) return 'Enter a name.';
  return slugFrom(name).length < 3 ? 'Use at least 3 letters or numbers.' : '';
}

/** A typed address with only what one can hold (L2-326 criterion 4). */
export function slugTyped(words: string) {
  return plain(words).replace(/[^a-z0-9-]/g, '');
}

/** Why a rule cannot be read, or nothing. The server says the same (L2-328 criterion 3). */
export function ruleProblem(rule: string) {
  if (rule.trim())
    try {
      compile(rule.trim(), 'collection');
    } catch (error) {
      return (error as Error).message;
    }
  return '';
}

/** What is wrong, by field. A section's field reads `sections.2.title`. */
export type Problems = Partial<
  Record<
    | keyof CollectionWords
    | 'alt'
    | 'focus'
    | 'events'
    | 'restaurants'
    | 'rule'
    | 'sections'
    | 'every'
    | 'headline'
    | 'mailIntro'
    | `sections.${number}.${keyof CollectionSection}`,
    string
  >
>;

/** What is wrong with the details, by field. The server says the same (L2-326 criteria 2 and 4). */
export function detailProblems({
  name,
  slug,
  sections,
  mode,
  rule,
}: Pick<CollectionWords, 'name' | 'slug'> & {
  sections: readonly CollectionSection[];
  mode: CollectionRow['mode'];
  rule: string;
}) {
  const problems: Problems = {};
  if (!name.trim()) problems.name = 'Enter a name.';
  if (slug.length < 3 || slug.length > 60) problems.slug = 'Use 3 to 60 characters.';
  else if (/^-|-$/.test(slug)) problems.slug = 'Start and end with a letter or number.';
  sections.forEach(({ kind, limit, source, query }, index) => {
    const unread = kind === 'carousel' && source === 'query' && ruleProblem(query);
    if (unread) problems[`sections.${index}.query`] = unread;
    if (kind === 'carousel' && (limit < 1 || limit > 30))
      problems[`sections.${index}.limit`] = 'Show 1 to 30 events.';
  });
  const unread = mode === 'rule' && ruleProblem(rule);
  if (unread) problems.rule = unread;
  return problems;
}

/** Everything the page still needs before families can see it, in the order of the form (L2-330 criterion 4). */
export function publishProblems(
  draft: CollectionWords & {
    events: readonly CollectionEvent[];
    sections: readonly EditedSection[];
    mode: CollectionRow['mode'];
    rule: string;
  },
  others: readonly CollectionChoice[],
  /** How many events a query finds, once that is known. */
  found: (query: string) => number | undefined = () => undefined,
) {
  const { name, ...rest } = detailProblems(draft);
  const problems: Problems = name ? { name } : {};
  if (!draft.tagline.trim()) problems.tagline = 'Enter a tagline.';
  if (rest.slug) problems.slug = rest.slug;
  if (!draft.hero) problems.hero = 'Choose a hero image.';
  else if (!draft.hero.alt.trim()) problems.alt = 'Enter alt text.';
  draft.sections.forEach((section, index) => {
    const need = (field: keyof CollectionSection, message: string) => {
      if (!`${section[field]}`.trim()) problems[`sections.${index}.${field}`] = message;
    };
    if (section.kind === 'carousel') {
      need('title', 'Enter a title.');
      if (section.source === 'query') need('query', 'Enter a query.');
    } else if (section.kind === 'featured') {
      need('eventId', 'Choose an event.');
      need('why', 'Say why you picked it.');
    } else {
      need('heading', 'Enter a heading.');
      need('text', 'Enter some text.');
    }
    for (const field of ['query', 'limit'] as const) {
      const at = `sections.${index}.${field}` as const;
      if (rest[at]) problems[at] = rest[at];
    }
  });
  // The page leaves out a section with nothing to show, and a signup on its own is not a page.
  // A query that has no answer yet is left to the server. One with a problem is listed above.
  const shows = draft.sections.some(({ kind, event, source, query }) =>
    kind === 'carousel'
      ? source === 'self'
        ? draft.events.length
        : source === 'query'
          ? (found(query.trim()) ?? 1)
          : others.find(({ id }) => id === source)?.events
      : kind === 'text' || (kind === 'featured' && event),
  );
  if (!shows) problems.sections = 'No section shows anything yet. Choose events or add a text.';
  if (rest.rule) problems.rule = rest.rule;
  return problems;
}

/** A section with the featured event it names, while families could see that event. */
export type EditedSection = CollectionSection & { event?: CollectionEvent };

export const sectionKinds: Record<CollectionSection['kind'], { label: string; icon: IconName }> = {
  carousel: { label: 'Carousel', icon: 'gallery' },
  text: { label: 'Text', icon: 'type' },
  featured: { label: 'Featured event', icon: 'star' },
  signup: { label: 'Email signup', icon: 'mail' },
};

/** A section as "Add section" makes it, with the design's first words. */
export function newSection(kind: CollectionSection['kind']): EditedSection {
  return {
    kind,
    title: kind === 'carousel' ? 'New carousel' : '',
    source: 'self',
    query: '',
    limit: 12,
    heading: kind === 'signup' ? 'Get updates' : '',
    text: kind === 'signup' ? 'We’ll email you when new events are added.' : '',
    eventId: '',
    why: '',
  };
}

/** What a section is called in its row and its buttons (L2-329 criterion 2). */
export function sectionTitle({ kind, title, heading, eventId, event }: EditedSection) {
  if (kind === 'featured')
    return event?.title ?? (eventId ? 'This event has ended' : 'Choose an event');
  return (kind === 'carousel' ? title : heading).trim() || `Untitled ${kind}`;
}

/** Where a carousel's events come from. */
export function sourceName(source: string, others: readonly CollectionChoice[]) {
  if (source === 'query') return 'a query';
  return source === 'self'
    ? 'this collection'
    : (others.find(({ id }) => id === source)?.name ?? 'a collection that isn’t published');
}

const toronto = { timeZone: 'America/Toronto' };
const year = new Intl.DateTimeFormat('en-GB', { ...toronto, year: 'numeric' });
const date = new Intl.DateTimeFormat('en-GB', { ...toronto, day: 'numeric', month: 'short' });
const count = new Intl.NumberFormat('en-CA');

/** "just now", "30 minutes ago", "3 hours ago", "yesterday", "11 Jun", "11 Jun 2025". */
export function editedWhen(at: string, now = new Date()) {
  const then = new Date(at);
  const minutes = Math.floor((now.getTime() - then.getTime()) / 60_000);
  if (minutes < 1) return 'just now';
  if (minutes < 60) return minutes === 1 ? '1 minute ago' : minutes + ' minutes ago';
  const hours = Math.floor(minutes / 60);
  if (hours < 12 || date.format(then) === date.format(now))
    if (hours < 24) return hours === 1 ? '1 hour ago' : hours + ' hours ago';
  if (hours < 48 && date.format(then) === date.format(new Date(now.getTime() - 86_400_000)))
    return 'yesterday';
  const day = date.format(then);
  return year.format(then) === year.format(now) ? day : `${day} ${year.format(then)}`;
}

/** A row with its facts in words, for the list and the top of its own page (L2-325, L2-326). */
export function described(row: CollectionRow) {
  return {
    ...row,
    address: 'oggio.ca/c/' + row.slug,
    link: 'https://oggio.ca/c/' + row.slug,
    state:
      row.status === 'published'
        ? 'Published'
        : row.status === 'scheduled'
          ? 'Goes live ' + scoreTime(row.goesLiveAt!)
          : 'Draft',
    total: count.format(row.events),
    /** "18 events" */
    size: count.format(row.events) + (row.events === 1 ? ' event' : ' events'),
    chosen:
      (row.events === 1 ? 'event' : 'events') +
      (row.mode === 'rule' ? ' · updates itself' : ' · hand-picked'),
    readers:
      row.subscribers === null
        ? 'Emails off'
        : count.format(row.subscribers) + (row.subscribers === 1 ? ' subscriber' : ' subscribers'),
    edited: editedWhen(row.editedAt) + ' by ' + row.editedBy,
  };
}
