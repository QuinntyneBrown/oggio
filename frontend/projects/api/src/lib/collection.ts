/** One event in a collection's public answer. A fact Oggio does not hold is absent (L2-332 criterion 10). */
export interface CollectionCard {
  id: string;
  slug: string;
  title: string;
  /** In the event's own zone, with its offset. */
  start: string;
  venue: string;
  price?: number;
  ages?: { min: number; max: number };
  photo?: { src: string; alt: string };
  /** The organiser's listing. */
  url?: string;
}

/** One published collection, the same for everyone, from `GET /api/collections/{slug}` (L2-342). */
export interface CollectionView {
  slug: string;
  name: string;
  tagline: string;
  intro: string[];
  /** The collection's own events that qualify now. */
  count: number;
  /** The date of the last publish, in Toronto. */
  updatedOn: string;
  hero: {
    images: { src: string; width: number }[];
    alt: string;
    focus: 'top' | 'middle' | 'bottom';
    /** Present and true for a hero made with AI (L2-367). */
    illustration?: boolean;
  };
  share: { photo: string };
  /** In the team's order. A section with nothing to show is absent. */
  sections: (
    | { kind: 'carousel'; title: string; events: CollectionCard[] }
    | { kind: 'text'; heading: string; paragraphs: string[] }
    | { kind: 'featured'; event: CollectionCard; why: string }
    | { kind: 'signup'; heading: string; text: string; every: string }
  )[];
}

/** A saved draft in the same shape, for the team's preview. It may still lack its hero (L2-333 criterion 6). */
export type CollectionDraftView = Omit<CollectionView, 'hero' | 'share'> &
  Partial<Pick<CollectionView, 'hero'>>;

/** The collection's one public address, as it is shared. */
export function collectionAddress(slug: string) {
  return 'https://oggio.ca/c/' + slug;
}
