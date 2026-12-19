import type { Pick } from './pick';
export interface Day {
  unfilteredCarousels?: boolean;
  films?: FilmRelease[];
  filmSearch?: boolean;
  confidence: string;
  date: string;
  checkedCount: number;
  optionCount?: number;
  awaitingSources?: boolean;
  plansFilledDay?: boolean;
  /** Personalisation left out every outing that would otherwise have been picked. */
  personalisationFilteredDay?: boolean;
  recheckAfterSeconds?: number | null;
  travelLimit?: number;
  travelMode?: 'walk' | 'drive';
  planLabel?: string | null;
  picks: Pick[];
}

export interface FilmRelease {
  id: number;
  title: string;
  release: string;
  certificate: string;
  runtime: number;
  poster: string;
  ratingSource?: string | null;
  overview: string;
  genres: string;
  /** Canada has no date yet, so this is the United States one. */
  expected?: boolean;
  /** In a Today carousel, always `['culture']` for the vibe chips (L2-415). */
  vibes?: string[];
}
