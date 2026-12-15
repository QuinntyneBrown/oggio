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
  published: boolean;
  coverId: string | null;
  images: readonly EventImage[];
}

export interface Catalogue {
  events: AdminEvent[];
  defaultId: string;
}

export function eventRow(event: AdminEvent, liveId: string) {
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
    keywords: [event.title, event.venue, event.organiser].join(' ').toLowerCase(),
    actions: [
      { label: 'Manage images', icon: 'images' },
      {
        label: live ? 'Already on the home page' : 'Put on the home page',
        icon: 'home',
        disabled: live || !!reason,
        hint: reason,
      },
    ] as const,
  };
}
