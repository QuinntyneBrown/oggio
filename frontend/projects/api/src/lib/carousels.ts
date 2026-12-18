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
}

/** One carousel on its own page. */
export interface CarouselPage extends TodayCarousel {
  /** The household's date. */
  date: string;
  weekend?: boolean;
  unfiltered?: boolean;
}

export interface CarouselDay {
  unfiltered?: boolean;
  carousels: TodayCarousel[];
  total: number;
}
