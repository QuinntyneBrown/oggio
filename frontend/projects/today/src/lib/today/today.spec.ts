// Acceptance Test
// Traces to: L2-035, L2-037
import { provideRouter } from '@angular/router';
import { FAMILY } from '@oggio/api';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { Today } from './today';
it('distinguishes an empty day from a loading error and retries', async () => {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: FAMILY, useValue: { state: () => ({ steps: [] }) } },
      provideHttpClient(),
      provideHttpClientTesting(),
    ],
  });
  const f = TestBed.createComponent(Today);
  const http = TestBed.inject(HttpTestingController);
  TestBed.tick();
  expect(f.nativeElement.querySelector('[aria-busy="true"]').getAttribute('aria-label')).toBe(
    'Finding today’s picks',
  );
  expect(f.nativeElement.textContent).toContain('Checking this morning’s listings…');
  http.expectOne('/api/today').flush('', { status: 503, statusText: 'offline' });
  await f.whenStable();
  expect(f.nativeElement.textContent).not.toContain('Nothing worth');
  expect(f.nativeElement.querySelector('[role="alert"]').textContent).toContain(
    'We couldn’t check today’s plans.',
  );
  f.nativeElement.querySelector('button').click();
  TestBed.tick();
  http.expectOne('/api/today').flush({ date: '2026-07-11', checkedCount: 0, picks: [] });
  await vi.waitFor(() => http.expectOne('/api/forecast?days=7').flush([]));
  await f.whenStable();
  expect(f.nativeElement.textContent).toContain('Nothing worth');
});
