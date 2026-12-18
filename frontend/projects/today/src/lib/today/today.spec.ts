// Acceptance Test
// Traces to: L2-035, L2-037, L2-048
// Description: Show only confirmed quiet days and keep the count independent of the forecast.
import { provideRouter } from '@angular/router';
import { FAMILY } from '@oggio/api';
import { TestBed } from '@angular/core/testing';
import { HttpResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { of } from 'rxjs';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { Today } from './today';

/** The places-to-eat row has its own acceptance test; here it is off, so these tests see only the requests they expect. */
const feedOff = withInterceptors([
  (request, next) =>
    request.url === '/api/restaurants/feed'
      ? of(new HttpResponse({ body: { enabled: false, restaurants: [] } }))
      : next(request),
]);

function render(answers: Record<string, string> = {}) {
  const steps = Object.entries(answers).map(([key, value]) => ({ key, values: [value] }));
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: FAMILY, useValue: { state: () => ({ steps }) } },
      provideHttpClient(feedOff),
      provideHttpClientTesting(),
    ],
  });
  const f = TestBed.createComponent(Today);
  const http = TestBed.inject(HttpTestingController);
  TestBed.tick();
  return { f, http };
}

it('distinguishes an empty day from a loading error and retries', async () => {
  const { f, http } = render();
  expect(f.nativeElement.querySelector('[aria-busy="true"]').getAttribute('aria-label')).toBe(
    "Finding today's picks",
  );
  expect(f.nativeElement.textContent).toContain("Checking this morning's listings…");
  http.expectOne('/api/today').flush('', { status: 503, statusText: 'offline' });
  await f.whenStable();
  expect(f.nativeElement.textContent).not.toContain('Nothing worth');
  expect(f.nativeElement.querySelector('[role="alert"]').textContent).toContain(
    'We couldn’t check today’s plans.',
  );
  f.nativeElement.querySelector('button').click();
  TestBed.tick();
  http.expectOne('/api/today').flush({ date: '2026-07-11', checkedCount: 0, picks: [] });
  const reason = 'A 9-minute walk that fits your schedule. It starts after Mass.';
  await vi.waitFor(() =>
    http.expectOne('/api/forecast?days=7').flush([
      { date: '2026-07-11', picks: [] },
      { date: '2026-07-12', picks: [{ title: 'Storytime', reason }] },
    ]),
  );
  await f.whenStable();
  expect(f.nativeElement.textContent).toContain('Nothing worth');
  expect(f.nativeElement.querySelector('og-next-card').textContent).toContain(
    'Why it fits: ' + reason,
  );
  expect(f.nativeElement.querySelector('main p').textContent).toBe(
    'We checked 0 listings nearby. A slow day at home is a fine plan.',
  );
});

it('uses the limit actually checked when a legacy drive exceeds the slider range', async () => {
  const { f, http } = render({ name: 'Sam', travel: '60', cars: 'One' });
  http.expectOne('/api/today').flush({
    date: '2026-07-11',
    checkedCount: 1,
    travelLimit: 120,
    travelMode: 'drive',
    picks: [],
  });
  await vi.waitFor(() => http.expectOne('/api/forecast?days=7').flush([]));
  await f.whenStable();
  expect(f.nativeElement.querySelector('main p').textContent).toBe(
    'We checked 1 listing within a 120-minute drive. It didn’t suit your household. A slow day at home is a fine plan, Sam.',
  );
});

it.each([undefined, null, -1, 1.5, '0'])(
  'offers a retry instead of claiming a quiet day for checkedCount %s',
  async (checkedCount) => {
    const { f, http } = render();
    http.expectOne('/api/today').flush({ date: '2026-07-11', picks: [], checkedCount });
    await f.whenStable();
    const page = f.nativeElement;
    expect(page.querySelector('[role="alert"]')).not.toBeNull();
    expect(page.querySelector('og-empty-state button')?.textContent).toContain('Try again');
    expect(f.nativeElement.textContent).not.toContain('We checked');
    http.expectNone('/api/forecast?days=7');
  },
);

const quiet = { date: '2026-12-31', checkedCount: 3, picks: [] };
const next = {
  date: '2027-01-01',
  picks: [
    { title: 'New Year swim', reason: 'A short walk away.' },
    { title: 'Ice skating', reason: 'Free skating.' },
  ],
};
const later = { ...next, date: '2027-01-03' };

it.each([
  { scenario: 'tomorrow has no picks', week: [quiet, { ...next, picks: [] }, later] },
  { scenario: 'tomorrow is missing', week: [quiet, later] },
  { scenario: 'the forecast starts on another day', week: [next, later] },
  { scenario: 'the forecast is empty', week: [] },
  { scenario: 'the forecast request fails', week: undefined },
  { scenario: 'the preview has no reason', week: [quiet, { ...next, picks: [{ title: 'Swim' }] }] },
])('keeps today without a preview when $scenario', async ({ week }) => {
  const { f, http } = render({ name: 'Jo', cars: 'None', travel: '15' });
  http.expectOne('/api/today').flush(quiet);
  const forecast = await vi.waitFor(() => http.expectOne('/api/forecast?days=7'));
  if (week) forecast.flush(week);
  else forecast.flush('', { status: 503, statusText: 'offline' });
  await f.whenStable();
  expect(f.nativeElement.querySelector('main p').textContent).toBe(
    'We checked 3 listings within a 15-minute walk. None suited your household. A slow day at home is a fine plan, Jo.',
  );
  // Coming up still links to the week; only the tomorrow preview is absent.
  expect(f.nativeElement.querySelector('main a.next-card')).toBeNull();
});

it('previews only the first pick for the next household date across New Year', async () => {
  const { f, http } = render();
  http.expectOne('/api/today').flush(quiet);
  await vi.waitFor(() => http.expectOne('/api/forecast?days=7').flush([quiet, next, later]));
  await f.whenStable();
  const link = f.nativeElement.querySelector('main a.next-card');
  expect(link.getAttribute('href')).toBe('/ahead');
  expect(link.textContent).toContain('New Year swim');
  expect(link.textContent).toContain('A short walk away.');
  expect(f.nativeElement.textContent).not.toContain('Ice skating');
});
