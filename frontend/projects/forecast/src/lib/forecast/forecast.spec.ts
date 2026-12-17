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
  const pick = { title: 'Storytime', when: '11:00 AM – 11:45 AM', url: '', reason, afterPlan };
  const other = {
    title: 'Theatre',
    when: '2:00 PM – 3:30 PM',
    url: '',
    reason: 'A 5-minute walk that fits your schedule.',
  };
  TestBed.tick();
  TestBed.inject(HttpTestingController)
    .expectOne('/api/forecast?days=7')
    .flush([
      { date: '2026-07-11', confidence: 'Likely', picks: [pick, other] },
      { date: '2026-07-12', confidence: 'Early look', picks: [other, pick] },
      { date: '2026-07-13', confidence: 'Likely', picks: [pick] },
      { date: '2026-07-14', confidence: 'No picks', optionCount: 3, picks: [] },
      { date: '2026-07-15', confidence: 'No picks', optionCount: 0, picks: [] },
    ]);
  await f.whenStable();
  const host: HTMLElement = f.nativeElement;
  const [first, second] = host.querySelectorAll('.day');
  expect(first.textContent).toContain('Likely');
  expect(first.querySelector('.tag')?.textContent).toBe('After ' + afterPlan);
  expect(second.querySelector('.tag')).toBeNull();
  // Today names its other pick. Any other day says why its first one fits; the plan is in the tag.
  expect([...host.querySelectorAll('.day__note')].map((note) => note.textContent)).toEqual([
    'Plus Theatre at 2:00 PM',
    'A 5-minute walk that fits your schedule.',
    'A 9-minute walk that fits your schedule.',
    'More nearby options',
    'Nothing fits yet',
  ]);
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
  f.nativeElement.querySelector('og-empty-state button').click();
  TestBed.tick();
  http.expectOne('/api/forecast?days=30').flush([
    {
      date: '2026-07-11',
      confidence: 'Likely',
      picks: [
        { title: 'Splash', when: '10:00 AM', url: 'https://example.org/pool', reason: 'Nearby.' },
      ],
    },
  ]);
  await f.whenStable();
  expect(f.nativeElement.querySelector('og-day-panel').textContent).toContain('Likely');
  http.verify();
});
