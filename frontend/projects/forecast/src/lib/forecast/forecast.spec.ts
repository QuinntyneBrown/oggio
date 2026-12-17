// Acceptance Test
// Traces to: L2-040, L2-041, L2-042, L2-048
// Description: Open month details and retry the latest range after a failed request.
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { SharingClient } from '@oggio/api';
import { Forecast } from './forecast';

const sharingOff = {
  provide: SharingClient,
  useValue: { check: () => Promise.resolve(false), address: () => null },
};

it('shows the first pick’s full plan in the summary independently of its shortened reason', async () => {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), sharingOff],
  });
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
  const [first, second] = host.querySelectorAll('.day');
  expect(first.textContent).toContain('Likely');
  expect(first.querySelector('.tag')?.textContent).toBe('After ' + afterPlan);
  expect(second.querySelector('.tag')).toBeNull();
  host.querySelectorAll<HTMLButtonElement>('[role=tab]')[1].click();
  TestBed.tick();
  TestBed.inject(HttpTestingController)
    .expectOne('/api/forecast?days=30')
    .flush([{ date: '2026-07-11', confidence: 'Likely', picks: [pick, other] }]);
  await f.whenStable();
  expect(host.querySelector('article')?.textContent).toContain('Why it fits: ' + reason);
  expect(host.querySelector('og-day-panel .tag')?.textContent).toBe('After ' + afterPlan);
  expect(host.querySelector('og-event-card')?.textContent).toContain('Theatre');
});

it('keeps the newest range when requests race and retries that range', async () => {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), sharingOff],
  });
  const f = TestBed.createComponent(Forecast);
  const http = TestBed.inject(HttpTestingController);
  TestBed.tick();
  const week = http.expectOne('/api/forecast?days=7');
  expect(f.nativeElement.textContent).toContain('Checking the forecast');
  f.nativeElement.querySelectorAll('[role=tab]')[1].click();
  TestBed.tick();
  expect(week.cancelled).toBe(true);
  http.expectOne('/api/forecast?days=30').flush(null, { status: 503, statusText: 'Unavailable' });
  await f.whenStable();
  f.nativeElement.querySelector('.actions button').click();
  TestBed.tick();
  http.expectOne('/api/forecast?days=30').flush([
    {
      date: '2026-07-11',
      confidence: 'Likely',
      picks: [{ title: 'Splash', url: 'https://example.org/pool' }],
    },
  ]);
  await f.whenStable();
  expect(f.nativeElement.querySelector('og-day-panel').textContent).toContain('Likely');
  http.verify();
});
