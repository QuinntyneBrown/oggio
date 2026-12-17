import type { CollectionRow, CollectionWords } from './collections-api';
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

/** What is wrong with the details, by field. The server says the same (L2-326 criteria 2 and 4). */
export function detailProblems({ name, slug }: Pick<CollectionWords, 'name' | 'slug'>) {
  const problems: Partial<Record<keyof CollectionWords | 'alt' | 'focus' | 'events', string>> = {};
  if (!name.trim()) problems.name = 'Enter a name.';
  if (slug.length < 3 || slug.length > 60) problems.slug = 'Use 3 to 60 characters.';
  else if (/^-|-$/.test(slug)) problems.slug = 'Start and end with a letter or number.';
  return problems;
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
