import { HttpBackend, HttpEvent, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable, shareReplay } from 'rxjs';

const TODAY = '/api/today';
const FRESH_MS = 10_000;
let started: { events: Observable<HttpEvent<unknown>>; at: number } | undefined;

/**
 * Today needs the household check and its own data. The route guard waits for the first
 * before the page asks for the second, so the two ran one after the other. This starts
 * Today's request beside the check. The page's own request then picks it up, once.
 */
export function startToday(backend: HttpBackend) {
  started = {
    events: backend.handle(new HttpRequest('GET', TODAY)).pipe(shareReplay()),
    at: Date.now(),
  };
  // A failed head start is only used if the page asks; nobody else is listening.
  started.events.subscribe({ error: () => undefined });
}

export const todayHeadStart: HttpInterceptorFn = (request, next) => {
  const early = started;
  if (request.method !== 'GET' || request.url !== TODAY || !early) return next(request);
  started = undefined;
  return Date.now() - early.at <= FRESH_MS ? early.events : next(request);
};

export function backendForToday() {
  return inject(HttpBackend);
}
