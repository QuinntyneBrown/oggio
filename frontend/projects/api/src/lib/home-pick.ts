import { HttpClient } from '@angular/common/http';
import { inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of } from 'rxjs';
import type { PublicScore } from './score';

export interface HomePick {
  title: string;
  date: string;
  when: string;
  location: string;
  cost: string;
  image: string;
  alt: string;
  id?: string;
  score?: PublicScore;
}

// The original editorial pick is bundled with both apps for offline and first-run use.
export const originalHomePick: HomePick = {
  title: 'Charlie Brown Christmas',
  date: '2026-12-19',
  score: { number: null },
  when: '2:00 PM – 3:30 PM',
  location: 'Hugh’s Room Live, Toronto',
  cost: 'From $16.37',
  image: '/images/charlie-brown-christmas.jpg',
  alt: 'A jazz trio performing A Charlie Brown Christmas for a multicultural Toronto family audience at Hugh’s Room Live',
};

export function homePick() {
  return toSignal(readHomePick(), { initialValue: originalHomePick });
}

export function readHomePick() {
  return inject(HttpClient)
    .get<HomePick | null>('/api/home-pick', { credentials: 'omit' })
    .pipe(
      map((pick) => pick ?? originalHomePick),
      catchError(() => of(originalHomePick)),
    );
}
