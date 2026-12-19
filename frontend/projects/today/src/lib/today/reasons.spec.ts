// Acceptance Test
// Traces to: L2-073, L2-074
// Description: Reasons keep the template until rephrasing is requested and fall back if local wording fails.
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
import { REASONS } from '../reasons';

it('keeps the template until requested and falls back if local wording fails', async () => {
  const explain = vi
    .fn()
    .mockRejectedValueOnce(new Error())
    .mockResolvedValueOnce('Only a short walk away.');
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: FAMILY, useValue: { state: () => ({ steps: [] }) } },
      provideHttpClient(feedOff),
      provideHttpClientTesting(),
      { provide: REASONS, useValue: { available: async () => true, explain } },
    ],
  });
  const f = TestBed.createComponent(Today);
  TestBed.tick();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/today').flush({
    date: '2026-07-11',
    confidence: 'Verified',
    picks: [
      {
        id: 'pool',
        title: 'Pool',
        url: 'https://example.org',
        reason: 'A short walk.',
        verifiedToday: true,
      },
    ],
  });
  // The rows under the picks are asked for once the picks are up.
  await vi.waitFor(() => http.expectOne('/api/today/carousels').flush({ carousels: [], total: 0 }));
  await f.whenStable();
  http.expectNone('/api/forecast?days=7');
  const host: HTMLElement = f.nativeElement;
  // The reason and Rephrase wait behind the strip's ⋯ (L2-237).
  host.querySelector<HTMLButtonElement>('button[aria-haspopup="menu"]')!.click();
  await f.whenStable();
  expect(host.textContent).toContain('A short walk.');
  expect(explain).not.toHaveBeenCalled();
  const button = Array.from(host.querySelectorAll('button')).find((control) =>
    control.textContent.includes('Rephrase on this device'),
  );
  assert.isDefined(button);
  button.click();
  await Promise.resolve();
  await f.whenStable();
  expect(host.textContent).toContain('A short walk.');
  button.click();
  await Promise.resolve();
  await f.whenStable();
  expect(host.textContent).toContain('Only a short walk away.');
  expect(host.textContent).toContain('Reworded on this device');
});
