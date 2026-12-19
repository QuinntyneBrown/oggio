import type { FilmRelease } from './day';

/** One event in a carousel. `start` is already in the household's zone, with its offset. */
export interface CarouselEvent {
  id: string;
  title: string;
  venue: string;
  start: string;
  /** A bundled event without a feed listing has a published cost but no travel estimate or event page. */
  minutes: number | null;
  cost?: string;
  mode: 'drive' | 'walk';
  price: number | null;
  imagePath: string | null;
  url: string;
  score: number | null;
  provider?: string | null;
  /** What Today's vibe chips filter by (L2-415): outdoors, animals, creative, culture, music, active, free, little. */
  vibes?: string[];
}

export interface TodayCarousel {
  /** Public slug of the first published source, in selection order. */
  collectionSlug?: string;
  slug: string;
  title: string;
  note: string;
  size: 'standard' | 'wide';
  /** Every qualifying event, of which `events` may hold only the first ten. */
  count: number;
  events: CarouselEvent[];
  /** Films of a "From tags" or "From a query" carousel, soonest first, as `GET /api/films` gives them (L2-414). Absent when none. */
  films?: FilmRelease[];
  /** Places to eat of a "From tags" or "From a query" carousel, by name (L2-414). Absent when none. */
  restaurants?: CarouselRestaurant[];
}

/** A place to eat in a carousel, as a card of `GET /api/restaurants` gives it (L2-375). */
export interface CarouselRestaurant {
  slug: string;
  name: string;
  cuisine: string;
  summary: string;
  area: string;
  /** 1 to 4; 0 or null is unknown. */
  priceRange: number | null;
  openNow: boolean;
  note?: string;
  cover?: { src: string; alt: string; illustration?: boolean };
}

/** One carousel on its own page. */
export interface CarouselPage extends TodayCarousel {
  /** The household's date. */
  date: string;
  weekend?: boolean;
  unfiltered?: boolean;
}

/** Top 10 for you this week (L2-416), ranked. Empty when fewer than three events qualify. */
export interface TodayTop {
  events: CarouselEvent[];
}

export interface CarouselDay {
  unfiltered?: boolean;
  carousels: TodayCarousel[];
  total: number;
}
