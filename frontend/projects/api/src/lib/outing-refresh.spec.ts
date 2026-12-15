// Acceptance Test
// Traces to: L2-037, L2-051
// Description: Today refreshes once on the next interaction after an idle screen and rechecks a visible departure.
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { OutingsClient } from './outings-client';

afterEach(() => vi.useRealTimers());

it('lets the database sleep on an idle screen and refreshes once on the next interaction', async () => {
  vi.useFakeTimers();
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const http = TestBed.inject(HttpTestingController);
  const today = TestBed.runInInjectionContext(() => TestBed.inject(OutingsClient).today());
  const day = { date: '2026-07-11', picks: [], checkedCount: 0, recheckAfterSeconds: 7200 };
  TestBed.tick();
  http.expectOne('/api/today').flush(day);
  await vi.advanceTimersByTimeAsync(1);
  TestBed.tick();
  await vi.advanceTimersByTimeAsync(8 * 60 * 60_000);
  TestBed.tick();
  expect(today.refreshPending()).toBe(true);
  http.expectNone('/api/today');
  document.dispatchEvent(new Event('keydown'));
  document.dispatchEvent(new Event('pointerdown'));
  TestBed.tick();
  http.expectOne('/api/today').flush({ ...day, date: '2026-07-12' });
  await vi.advanceTimersByTimeAsync(1);
  TestBed.tick();
  expect(today.refreshPending()).toBe(false);
  expect(today.resource.value()?.date).toBe('2026-07-12');
  http.verify();
});

it('rechecks a visible departure, pauses for search and catches up on return', async () => {
  vi.useFakeTimers();
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const http = TestBed.inject(HttpTestingController);
  const paused = signal(false);
  const forecast = TestBed.runInInjectionContext(() =>
    TestBed.inject(OutingsClient).forecast(() => 7, paused),
  );
  const url = '/api/forecast?days=7';
  const days = [{ date: '2026-07-11', recheckAfterSeconds: 25 }];
  TestBed.tick();
  http.expectOne(url).flush(days);
  await vi.advanceTimersByTimeAsync(1);
  TestBed.tick();
  await vi.advanceTimersByTimeAsync(25_001);
  TestBed.tick();
  http.expectOne(url).flush(days);
  paused.set(true);
  await vi.advanceTimersByTimeAsync(1);
  TestBed.tick();
  await vi.advanceTimersByTimeAsync(20 * 60_000);
  document.dispatchEvent(new Event('pointerdown'));
  TestBed.tick();
  http.expectNone(url);
  expect(forecast.refreshPending()).toBe(false);
  paused.set(false);
  await vi.advanceTimersByTimeAsync(1);
  TestBed.tick();
  await vi.advanceTimersByTimeAsync(1);
  TestBed.tick();
  http.expectOne(url).flush(days);
  http.verify();
});
