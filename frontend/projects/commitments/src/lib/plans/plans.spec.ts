import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { FAMILY } from '@oggio/api';
import { Plans } from './plans';
it('shows weekly plans and deletes a selected one', async () => {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: FAMILY, useValue: { state: () => ({ next: null, steps: [] }) } },
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const f = TestBed.createComponent(Plans);
  await f.whenStable();
  const editor: HTMLFormElement = f.nativeElement.querySelector('form');
  expect(editor.inert).toBe(true);
  http
    .expectOne('/api/commitments')
    .flush([{ id: 'a', name: 'Gym', day: 'Sunday', start: '12:00', end: '13:00' }]);
  await Promise.resolve();
  await f.whenStable();
  expect(editor.inert).toBe(false);
  expect(f.nativeElement.textContent).toContain('Gym');
  f.nativeElement.querySelector('[aria-label="Remove Gym"]').click();
  http.expectOne({ method: 'DELETE', url: '/api/commitments/a' }).flush(null);
  await Promise.resolve();
  await f.whenStable();
  expect(f.nativeElement.textContent).not.toContain('Gym');
});
