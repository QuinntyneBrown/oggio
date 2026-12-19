import type { EventFacts } from './carousels-api';

export interface Admin {
  id: string;
  name: string;
  email: string;
  initials: string;
  lastSeen: string;
  role: 'Editor' | 'Owner';
  pending?: boolean;
}

export interface Session {
  me: Admin | null;
  configured: boolean;
  emailInvites: boolean;
  /** Collections ship behind a switch (L2-325). */
  collections?: boolean;
  unfilteredCarousels?: boolean;
  /** Whether the server can make pictures with Nano Banana (L2-366). */
  imageGeneration?: boolean;
  deniedEmail?: string;
}

export interface EventImage {
  id: string;
  src: string;
  alt: string;
  size: string;
  dims: string;
  uploadedBy: string;
  uploadedAt: string;
  /** Where a picture that was not uploaded came from (L2-350). `generated` is one from Nano Banana. */
  origin?: string | null;
  model?: string | null;
  prompt?: string | null;
}

/** One picture the model made, kept on the server until it is used (L2-366). */
export interface GeneratedOption {
  id: string;
  src: string;
  alt: string;
}

export interface AdminEvent {
  id: string;
  title: string;
  venue: string;
  day: string;
  date: string;
  isoDate: string;
  time: string;
  cost: string;
  organiser: string;
  /** The organiser's listing, when a source listed the event (L2-407 criterion 11). */
  url?: string | null;
  published: boolean;
  coverId: string | null;
  images: readonly EventImage[];
}

/** The number families see, and the number an admin has to decide about (L2-128). */
export interface ListedScore {
  number: number | null;
  overridden: boolean;
  proposed: number | null;
}

export interface Catalogue {
  events: AdminEvent[];
  defaultId: string;
  scores?: Record<string, ListedScore>;
  today?: string;
  activities?: string[];
  /** Each area with the cities its listed events are in (L2-405). */
  areas?: { name: string; also: string[]; cities: string[] }[];
  facts?: Record<
    string,
    Omit<
      EventFacts,
      'date' | 'organiser' | 'checkedAt' | 'distance' | 'driveMinutes' | 'reason'
    > & {
      /** The Toronto day a source last listed the event (L2-390). None for an event from no source. */
      lastChecked?: string | null;
    }
  >;
}

export interface ScoreFactor {
  label: string;
  weight: number;
  rating: number | null;
  contribution: number | null;
  reason: string | null;
}

export interface ScoreEntry {
  kind: 'first' | 'scored' | 'held' | 'cleared' | 'override' | 'revert' | 'accepted';
  number: number | null;
  from: number | null;
  actor: string | null;
  at: string;
}

export interface ScorePage {
  event: AdminEvent;
  number: number | null;
  engineNumber: number | null;
  overridden: boolean;
  note: { name: string; at: string; reason: string } | null;
  proposed: number | null;
  sources: number;
  scoredAt: string | null;
  factors: ScoreFactor[];
  history: ScoreEntry[];
  /** The engine's reason for a held change. */
  cause: string | null;
  /** A decision names the version it was made against (L2-069). */
  version: string;
}

const unscored: ListedScore = { number: null, overridden: false, proposed: null };

export function eventRow(event: AdminEvent, liveId: string, score: ListedScore = unscored) {
  const cover = event.images.find((image) => image.id === event.coverId);
  const missing = event.images.filter((image) => !image.alt.trim()).length;
  const issue = !event.images.length
    ? 'No images'
    : missing
      ? missing + ' missing alt text'
      : !cover
        ? 'No cover'
        : '';
  const reason = !cover
    ? 'Needs a cover image'
    : !event.published
      ? 'Draft — publish it first'
      : !cover.alt.trim()
        ? 'Cover needs alt text'
        : '';
  const live = event.id === liveId;
  return {
    event,
    cover,
    live,
    issue,
    reason,
    missing,
    score,
    keywords: [event.title, event.venue, event.organiser].join(' ').toLowerCase(),
    actions: [
      { label: 'Manage images', icon: 'images', opens: true },
      { label: 'Score and override', icon: 'gauge', opens: true },
      { label: 'Details', icon: 'pencil', opens: true },
      { label: 'Hide similar', icon: 'eye-off', opens: true },
      {
        label: live ? 'Already on the home page' : 'Put on the home page',
        icon: 'home',
        disabled: live || !!reason,
        hint: reason,
        opens: true,
      },
    ] as const,
  };
}

/** The first prompt for an event's picture (L2-364 criterion 2). The image control sends it as it is (L2-410). */
export function imagePrompt(event: Pick<AdminEvent, 'title' | 'venue'>) {
  return `Natural photograph of families at “${event.title}”, at ${event.venue}, children in the foreground, soft daylight, documentary style`;
}
