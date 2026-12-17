/** One event of a collection, in the words its card shows (L2-332). */
export interface CollectionEvent {
  id: string;
  href: string;
  title: string;
  /** "Sat 13 Jun · 11:30 AM". */
  when: string;
  venue: string;
  /** "Brewer Park · Free · All ages". */
  where: string;
  /** The card's accessible name, with the day and month in full. */
  name: string;
  photo?: string;
  /** The organiser's listing. */
  listing?: string;
}

/** One section, in the team's order (L2-329). */
export type CollectionSection =
  | { kind: 'carousel'; title: string; events: readonly CollectionEvent[] }
  | { kind: 'text'; heading: string; paragraphs: readonly string[] }
  | { kind: 'featured'; event: CollectionEvent; why: string }
  | { kind: 'signup'; heading: string; text: string; often: string; inside: string };

export interface CollectionHeroImage {
  src: string;
  srcset: string;
  alt: string;
  /** The edge every crop keeps in view. */
  focus: 'top' | 'middle' | 'bottom';
  /** Made with AI, not photographed. The hero carries a label (L2-367). */
  illustration?: boolean;
}

/** Everything the page draws. It is the same for everyone who opens it. */
export interface CollectionContent {
  name: string;
  tagline: string;
  intro: readonly string[];
  /** The collection's own events that qualify now. */
  count: number;
  /** `oggio.ca/c/{slug}`. */
  address: string;
  /** "13 June". */
  updated: string;
  /** None yet, in the preview of a draft. */
  hero: CollectionHeroImage | null;
  sections: readonly CollectionSection[];
}

export const eventCount = (count: number) => `${count} event${count === 1 ? '' : 's'}`;
