// Acceptance Test
// Traces to: L2-077
// Description: Offer recovery when loading the household fails.
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { FAMILY } from '@oggio/api';
import { routes } from './app.routes';
it('offers recovery if the household cannot load', async () => {
  TestBed.configureTestingModule({
    providers: [
      provideRouter(routes),
      { provide: FAMILY, useValue: { restore: vi.fn().mockRejectedValue(new Error('offline')) } },
    ],
  });
  const harness = await RouterTestingHarness.create('/today');
  expect(harness.routeNativeElement?.textContent).toContain('Try again');
});
