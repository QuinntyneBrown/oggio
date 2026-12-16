// Acceptance Test
// Traces to: L2-064, L2-065, L2-229
// Description: Reopen saved edits safely, including an interrupted change to who lives at home.
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ACCOUNTS, FAMILY, type Household, type Step } from '@oggio/api';
import { routes } from '../app.routes';

function answer(key: string, ...values: string[]): Step {
  return {
    key,
    question: key,
    kind: 'choice',
    options: null,
    percent: 100,
    optional: false,
    values,
  };
}

async function open(path: string, state: Household) {
  TestBed.configureTestingModule({
    providers: [
      provideRouter(routes),
      { provide: FAMILY, useValue: { restore: async () => state, state: () => state } },
      // A household with no account.
      { provide: ACCOUNTS, useValue: { account: () => null } },
    ],
  });
  const harness = await RouterTestingHarness.create(path);
  return { router: TestBed.inject(Router), harness };
}

it('keeps nonexistent children and excluded answers out of direct links', async () => {
  const { router } = await open('/household/edit/partner', {
    next: null,
    steps: [answer('name', 'Cam'), answer('home', 'Just me')],
  });
  expect(router.url).toBe('/household');
  for (const path of ['children', 'children/1/name', 'children/0/name', 'unknown']) {
    await router.navigateByUrl('/household/edit/' + path);
    expect(router.url).toBe('/household');
  }
});

it('resumes a pending partner group inside Household and still lets the visitor go back', async () => {
  const { router, harness } = await open('/ahead', {
    next: 'partner',
    returnToHousehold: true,
    steps: [answer('name', 'Cam'), answer('home', 'Me and a partner')],
  });
  expect(router.url).toBe('/household/edit/partner');
  expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toContain('Partner');
  await harness.navigateByUrl('/household');
  expect(router.url).toBe('/household');
  expect(
    harness.routeNativeElement?.querySelector('a[href="/household/edit/partner"]')?.textContent,
  ).toContain('Not set');
});

it('only displays the public location label even if an older household has no place name', async () => {
  const { harness } = await open('/household/edit/faith', {
    next: null,
    steps: [answer('name', 'Cam'), answer('home', 'Just me'), answer('location', 'M5V 3L9')],
  });
  const text = harness.routeNativeElement?.textContent;
  expect(text).toContain('Saved location');
  expect(text).not.toContain('M5V');
});
