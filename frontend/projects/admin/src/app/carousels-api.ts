import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export const kinds: Record<string, string> = {
  editorial: 'Hand-picked',
  automatic: 'Automatic',
  personal: 'Personal',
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
  kind: 'editorial' | 'automatic' | 'personal';
  size: 'standard' | 'wide';
  title: string;
  note: string;
  showFrom: string | null;
  showUntil: string | null;
  rule: string | null;
  signal: string | null;
  eventIds: string[];
  version: number;
}

export interface CarouselRow extends Pick<
  CarouselDraft,
  'kind' | 'title' | 'size' | 'rule' | 'signal'
> {
  id: string;
  status: 'draft' | 'live' | 'paused';
  eventCount: number;
  issue: string | null;
}

export interface PickedEvent {
  id: string;
  title: string;
  day: string;
  venue: string;
  photo: string | null;
  score: number | null;
  time: string;
  cost: string;
}

export interface CarouselDetail {
  id: string;
  slug: string;
  draft: CarouselDraft;
  events: PickedEvent[];
  history: { summary: string; actor: string; at: string }[];
}

export interface CarouselPreview {
  title: string;
  note: string;
  coverage: string;
  events: PickedEvent[];
}

const root = '/api/admin/carousels';
const headers = { 'X-Oggio-Admin': '1' };

@Service()
export class CarouselsApi {
  private readonly http = inject(HttpClient);
  list() {
    return firstValueFrom(this.http.get<{ rows: CarouselRow[] }>(root));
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
  events(q: string) {
    return firstValueFrom(this.http.get<PickedEvent[]>(root + '/events', { params: { q } }));
  }
  preview(draft: CarouselDraft) {
    return firstValueFrom(this.http.post<CarouselPreview>(root + '/preview', draft, { headers }));
  }
}
