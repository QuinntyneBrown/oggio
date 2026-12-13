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
  http.expectOne('/api/today').flush('', { status: 503, statusText: 'offline' });
  await f.whenStable();
  expect(f.nativeElement.textContent).not.toContain('Nothing great');
  f.nativeElement.querySelector('button').click();
  TestBed.tick();
  http.expectOne('/api/today').flush({ date: '2026-07-11', picks: [] });
  await f.whenStable();
  expect(f.nativeElement.textContent).toContain('Nothing great');
});
