// Acceptance Test
// Traces to: L2-040, L2-041, L2-048
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { Forecast } from './forecast';

it('shows the first pick’s full plan in the summary independently of its shortened reason', async () => {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const f = TestBed.createComponent(Forecast);
  const afterPlan = 'Art & music rehearsal with the neighbourhood orchestra';
  const reason = 'A 9-minute walk that fits your schedule. It starts after Art & music…';
  const pick = { title: 'Storytime', url: '', reason, afterPlan };
  const other = { title: 'Theatre', url: '', reason: 'A 5-minute walk that fits your schedule.' };
  TestBed.tick();
  TestBed.inject(HttpTestingController)
    .expectOne('/api/forecast?days=7')
    .flush([
      { date: '2026-07-11', confidence: 'Likely', picks: [pick, other] },
      { date: '2026-07-12', confidence: 'Early look', picks: [other, pick] },
    ]);
  await f.whenStable();
  const host: HTMLElement = f.nativeElement;
  const [first, second] = host.querySelectorAll('summary');
  expect(first.textContent).toContain('Likely');
  expect(first.querySelector('.tag')?.textContent).toBe('After ' + afterPlan);
  expect(second.querySelector('.tag')).toBeNull();
  expect(host.querySelector('article')?.textContent).toContain('Why it fits: ' + reason);
});

it('shows day confidence then requests the selected month', async () => {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const f = TestBed.createComponent(Forecast);
  const http = TestBed.inject(HttpTestingController);
  TestBed.tick();
  http
    .expectOne('/api/forecast?days=7')
    .flush([{ date: '2026-07-11', confidence: 'Likely', picks: [] }]);
  await f.whenStable();
  expect(f.nativeElement.textContent).toContain('Likely');
  f.nativeElement.querySelectorAll('button')[1].click();
  TestBed.tick();
  http.expectOne('/api/forecast?days=30').flush([]);
});
