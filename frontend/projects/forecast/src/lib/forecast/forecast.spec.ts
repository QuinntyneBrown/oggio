import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { Forecast } from './forecast';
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
