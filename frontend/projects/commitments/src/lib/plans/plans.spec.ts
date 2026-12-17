// Acceptance Test
// Traces to: L2-027, L2-031
// Description: Order weekly plans, handle load failures and keep existing plans editable at the limit.
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { FAMILY } from '@oggio/api';
import { Plans } from './plans';

const url = '/api/commitments';
const todayUrl = '/api/today/plans';

async function render() {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: FAMILY, useValue: { state: () => ({ next: null, steps: [] }) } },
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(Plans);
  await fixture.whenStable();
  const root: HTMLElement = fixture.nativeElement;
  return {
    http,
    root,
    today: () => http.expectOne(todayUrl).flush([]),
    add: root.querySelector<HTMLButtonElement>('header button')!,
    async settle() {
      // Await both HTTP promises and the request wrapper's catch/finally.
      await new Promise((done) => setTimeout(done));
      await fixture.whenStable();
    },
  };
}

it('orders weekdays then times and disables only creation at the limit', async () => {
  const { root, add, http, today, settle } = await render();
  expect(add.disabled).toBe(true);
  const plan = {
    name: 'Gym',
    day: 'Tuesday',
    start: '12:00',
    end: '13:00',
    who: 'Everyone',
    where: '',
  };
  today();
  http
    .expectOne(url)
    .flush([
      { ...plan, id: 'a', name: 'Swim', day: 'Sunday' },
      ...Array.from({ length: 27 }, (_, i) => ({ ...plan, id: String(i) })),
      { ...plan, id: 'b', name: 'Dance', start: '10:00' },
      { ...plan, id: 'c', name: 'Chess', day: 'Monday' },
    ]);
  await settle();
  const titles = [...root.querySelectorAll('li h2')].map((element) => element.textContent);
  expect(titles).toEqual(['Chess', 'Dance', ...Array(27).fill('Gym'), 'Swim']);
  expect(root.querySelector<HTMLButtonElement>('[aria-label="Change Swim"]')!.disabled).toBe(false);
  expect(add.disabled).toBe(true);
  expect(root.querySelector('#plan-limit')?.textContent).toBe(
    'You can keep up to 30 weekly plans.',
  );
  expect(add.getAttribute('aria-describedby')).toBe('plan-limit');
  http.verify();
});

it('offers a retry after a failed list request instead of reporting an empty list', async () => {
  const { root, add, http, today, settle } = await render();
  today();
  http.expectOne(url).flush(null, { status: 503, statusText: 'Unavailable' });
  await settle();
  expect(root.querySelector('[role=alert]')?.textContent).toContain('We couldn’t load your plans.');
  expect(root.textContent).not.toContain('No regular plans');
  expect(add.disabled).toBe(true);
  const retry = [...root.querySelectorAll('button')].find(
    (button) => button.textContent.trim() === 'Try again',
  );
  retry!.click();
  today();
  http.expectOne(url).flush([]);
  await settle();
  expect(root.textContent).toContain('No regular plans');
  expect(add.disabled).toBe(false);
  http.verify();
});
