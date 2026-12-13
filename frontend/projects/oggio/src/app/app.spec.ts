// Acceptance Test
// Traces to: L2-079
import { FAMILY } from '@oggio/api';
import { TestBed } from '@angular/core/testing';
import { App } from './app';
it('identifies the app', async () => {
  TestBed.configureTestingModule({
    providers: [{ provide: FAMILY, useValue: { state: () => undefined } }],
  });
  const fixture = TestBed.createComponent(App);
  await fixture.whenStable();
  expect(fixture.nativeElement.querySelector('[role="img"]').getAttribute('aria-label')).toBe(
    'Oggio',
  );
});
