import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export const kinds: Record<string, string> = {
  editorial: 'Hand-picked',
  automatic: 'Automatic',
  personal: 'Personal',
  collections: 'From collections',
};
export const rules: Record<string, string> = {
  thisMorning: 'This morning',
  thisAfternoon: 'This afternoon',
  thisEvening: 'This evening',
  free: 'Free',
  closeToHome: 'Close to home',
  newOnOggio: 'New on Oggio',
  familyFavourites: 'Family favourites',
  thisWeekend: 'This weekend',
};
export const signals: Record<string, string> = {
  personInterest: 'A person’s interest',
  childrenTogether: 'Children together',
  faith: 'Faith',
  goodFits: 'Good fits',
  somethingYouSaved: 'Something you saved',
  aNightOut: 'A night out',
};

export interface CarouselDraft {
  kind: 'editorial' | 'automatic' | 'personal' | 'collections';
  size: 'standard' | 'wide';
  title: string;
  note: string;
  showFrom: string | null;
  showUntil: string | null;
  rule: string | null;
  signal: string | null;
  eventIds: string[];
  version: number;
  /** How the model tops up a hand-picked carousel. Null for the other kinds. */
  topUp: TopUp | null;
  /** The collections that fill it, in order. Only that kind has these three (L2-331). */
  collections?: string[];
  combine?: 'mix' | 'sequence';
  /** The most events to show. */
  limit?: number;
}

export type TopUp = 'off' | 'approve' | 'automatic';

export interface CarouselMatch {
  event: PickedEvent;
  reason: string;
}

export interface CarouselRow extends Pick<
  CarouselDraft,
  'kind' | 'title' | 'size' | 'rule' | 'signal'
> {
  id: string;
  status: 'draft' | 'live' | 'paused';
  sample?: SampleCheck;
  eventCount: number;
  /** How many collections fill it, for that kind only. */
  collections?: number | null;
  issue: string | null;
  toReview: number;
}

export interface SampleCheck {
  count: number;
  total: number;
  checkedAt: string;
  outsideDates: boolean;
}

export interface EventFacts {
  organiser: string;
  date: string;
  startTime: string;
  city: string;
  distance: number | null;
  driveMinutes: number | null;
  minAge: number | null;
  maxAge: number | null;
  activity: string[];
  category: string | null;
  price: number | null;
  verified: boolean;
  reason: string | null;
  checkedAt: string;
  /** The tags staff gave the event (L2-396). Absent means none. Admin only. */
  tags?: string[];
}

export interface PickedEvent {
  facts?: EventFacts;
  id: string;
  title: string;
  day: string;
  venue: string;
  photo: string | null;
  score: number | null;
  time: string;
  cost: string;
}

export interface CarouselList {
  rows: CarouselRow[];
  /** The order and statuses these rows were read at. */
  version: number;
}

export interface CarouselDetail {
  id: string;
  slug: string;
  status: CarouselRow['status'];
  draft: CarouselDraft;
  events: PickedEvent[];
  history: { summary: string; actor: string; at: string }[];
  /** Events waiting for review, and the reasons for those the model added itself. */
  waiting: CarouselMatch[];
  addedByAi: Record<string, string>;
}

export interface CarouselPreview {
  sample?: SampleCheck;
  title: string;
  note: string;
  coverage: string;
  events: PickedEvent[];
  /** The collection each event came from, by event ID. */
  from?: Record<string, string> | null;
}

/** A draft carousel the AI proposed. It reaches families only once an admin saves and publishes it. */
export interface SuggestedCarousel {
  id: string;
  title: string;
  note: string;
  size: CarouselDraft['size'];
  /** One sentence saying why. */
  reason: string;
  events: PickedEvent[];
  /** Why each event belongs, by event ID. */
  reasons: Record<string, string>;
}

export interface SuggestionList {
  suggestions: SuggestedCarousel[];
  /** False when the model is switched off. */
  available: boolean;
  /** The events a request for suggestions reads. */
  upcoming: number;
}

/** "From 2 collections" */
export const fromCollections = (count: number) =>
  `From ${count} ${count === 1 ? 'collection' : 'collections'}`;

const root = '/api/admin/carousels';
const suggestions = root + '/suggestions';
const headers = { 'X-Oggio-Admin': '1' };

@Service()
export class CarouselsApi {
  private readonly http = inject(HttpClient);
  list() {
    return firstValueFrom(this.http.get<CarouselList>(root));
  }
  get(id: string) {
    return firstValueFrom(this.http.get<CarouselDetail>(root + '/' + encodeURIComponent(id)));
  }
  create(draft: CarouselDraft) {
    return firstValueFrom(this.http.post<CarouselDetail>(root, draft, { headers }));
  }
  update(id: string, draft: CarouselDraft) {
    return firstValueFrom(
      this.http.put<CarouselDetail>(root + '/' + encodeURIComponent(id), draft, { headers }),
    );
  }
  act(id: string, action: 'publish' | 'pause' | 'resume', version: number) {
    return firstValueFrom(
      this.http.post<CarouselList>(this.path(id) + '/' + action, { version }, { headers }),
    );
  }
  order(ids: string[], version: number) {
    return firstValueFrom(
      this.http.put<CarouselList>(root + '/order', { ids, version }, { headers }),
    );
  }
  remove(id: string, version: number) {
    return firstValueFrom(
      this.http.delete<CarouselList>(this.path(id), { headers, params: { version } }),
    );
  }
  restore(id: string) {
    return firstValueFrom(
      this.http.post<CarouselList>(this.path(id) + '/restore', null, { headers }),
    );
  }
  private path(id: string) {
    return root + '/' + encodeURIComponent(id);
  }
  suggestions() {
    return firstValueFrom(this.http.get<SuggestionList>(suggestions));
  }
  suggestion(id: string) {
    return firstValueFrom(
      this.http.get<SuggestedCarousel>(suggestions + '/' + encodeURIComponent(id)),
    );
  }
  /** Ask the model now. The server allows one request a minute for each admin. */
  suggest() {
    return firstValueFrom(
      this.http.post<{ added: number; list: SuggestionList }>(suggestions, null, { headers }),
    );
  }
  dismiss(id: string, undo = false) {
    const path = `${suggestions}/${encodeURIComponent(id)}/${undo ? 'restore' : 'dismiss'}`;
    return firstValueFrom(this.http.post<SuggestionList>(path, null, { headers }));
  }
  /** Save a reviewed suggestion as an ordinary draft. */
  accept(id: string, draft: CarouselDraft) {
    const path = `${suggestions}/${encodeURIComponent(id)}/accept`;
    return firstValueFrom(this.http.post<CarouselDetail>(path, draft, { headers }));
  }
  match(title: string, note: string, exclude: string[]) {
    const body = { title, note, exclude };
    return firstValueFrom(
      this.http.post<CarouselMatch[]>(root + '/event-suggestions', body, { headers }),
    );
  }
  skip(id: string, eventIds: string[]) {
    const path = this.path(id) + '/top-ups/skip';
    return firstValueFrom(this.http.post<CarouselDetail>(path, { eventIds }, { headers }));
  }
  /** Upcoming events. Drives and distances start at `from`, a postal code, when one is given. */
  events(q: string, from: string | null = null) {
    const params: Record<string, string> = from ? { q, from } : { q };
    return firstValueFrom(this.http.get<PickedEvent[]>(root + '/events', { params }));
  }
  preview(draft: CarouselDraft) {
    return firstValueFrom(this.http.post<CarouselPreview>(root + '/preview', draft, { headers }));
  }
}
