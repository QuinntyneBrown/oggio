// Acceptance Test
// Traces to: L2-075, L2-076, L2-079
// Description: The app identifies itself and waits for the initial route before offering household navigation.
import { ACCOUNTS, FAMILY } from '@oggio/api';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { EMPTY } from 'rxjs';
import { App } from './app';

/** A household with no account: the app asks who is signed in and hears nobody. */
const anonymous = {
  provide: ACCOUNTS,
  useValue: {
    account: () => null,
    identify: () => Promise.resolve(null),
    clearFailedRead: () => {},
    sessionChanges: EMPTY,
  },
};
it('identifies the app', async () => {
  TestBed.configureTestingModule({
    providers: [anonymous, { provide: FAMILY, useValue: { state: () => undefined } }],
  });
  const fixture = TestBed.createComponent(App);
  await fixture.whenStable();
  expect(fixture.nativeElement.querySelector('[role="img"]').getAttribute('aria-label')).toBe(
    'Oggio',
  );
});

it('waits for the initial route before offering household navigation', async () => {
  const household = { next: null, steps: [] };
  TestBed.configureTestingModule({
    providers: [
      provideRouter([{ path: 'today', children: [] }]),
      anonymous,
      { provide: FAMILY, useValue: { state: () => household } },
    ],
  });
  const fixture = TestBed.createComponent(App);
  const link = () => fixture.nativeElement.querySelector('a[href="/household"]');
  // The session can finish loading before the first lazy route is ready.
  fixture.detectChanges();
  expect(link()).toBeNull();
  await TestBed.inject(Router).navigateByUrl('/today');
  await fixture.whenStable();
  expect(link()).not.toBeNull();
});
