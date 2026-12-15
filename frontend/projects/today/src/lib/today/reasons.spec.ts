// Acceptance Test
// Traces to: L2-036, L2-073, L2-074
// Description: Reasons keep the template until rephrasing is requested and fall back if local wording fails.
import { provideRouter } from '@angular/router';
import { FAMILY } from '@oggio/api';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { Today } from './today';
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
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: REASONS, useValue: { available: async () => true, explain } },
    ],
  });
  const f = TestBed.createComponent(Today);
  TestBed.tick();
  TestBed.inject(HttpTestingController)
    .expectOne('/api/today')
    .flush({
      date: '2026-07-11',
      confidence: 'Verified',
      picks: [
        { title: 'Pool', url: 'https://example.org', reason: 'A short walk.', verifiedToday: true },
      ],
    });
  await vi.waitFor(() =>
    TestBed.inject(HttpTestingController)
      .expectOne('/api/forecast?days=7')
      .flush('', { status: 503, statusText: 'offline' }),
  );
  await f.whenStable();
  const host = f.nativeElement;
  expect(host.textContent).toContain('A short walk.');
  expect(explain).not.toHaveBeenCalled();
  const button = host.querySelector('button');
  expect(button?.textContent).toContain('Rephrase on this device');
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
