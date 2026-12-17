// Acceptance Test
// Traces to: L2-040, L2-041, L2-042, L2-110, L2-111, L2-112
// Description: Search shows publisher facts in local time as one scrolled list, reorders them without another request and retries a clean calendar.
import type { WritableSignal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { OutingsClient, type DiscoveryEvent, type DiscoveryWindow } from '@oggio/api';
import type { PublicCollection } from '../web-calendars/calendar-client';
import { Discover } from './discover';

const entry: DiscoveryEvent = {
  title: 'School choir',
  venue: 'Hall',
  url: 'https://arts.example/choir',
  start: '2026-12-24T18:30:00-05:00',
  end: '2026-12-24T19:30:00-05:00',
  minutes: 10,
  price: 0,
  category: 'Music',
  interests: [],
  audience: 'Ages 8–12',
  minAge: 8,
  maxAge: 12,
  provider: 'Library',
  verifiedToday: false,
  confidence: 'Likely',
};
const calendar: DiscoveryWindow = {
  asOf: '2026-12-23T18:30:00-05:00',
  days: 7,
  timeZone: 'America/Toronto',
  travel: 'walk',
  travelLimit: 15,
  checkedCount: 12,
  events: [
    entry,
    ...Array.from({ length: 9 }, (_, i) => ({
      ...entry,
      title: 'Workshop ' + i,
      price: null,
      end: null,
    })),
  ],
};

function start() {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const view = TestBed.createComponent(Discover);
  view.componentRef.setInput('days', 7);
  view.componentRef.setInput(
    'listings',
    TestBed.runInInjectionContext(() => TestBed.inject(OutingsClient).discovery(() => 7)),
  );
  const host: HTMLElement = view.nativeElement;
  const http = TestBed.inject(HttpTestingController);
  const button = (label: string) =>
    Array.from(host.querySelectorAll('button')).find((b) => b.textContent.includes(label))!;
  TestBed.tick();
  const request = () => http.expectOne('/api/discovery?days=7');
  return { view, host, http, button, request };
}

it('renders publisher facts in local time as one scrolled list and reuses them for private searches', async () => {
  const { view, host, http, button, request } = start();
  request().flush(calendar);
  await view.whenStable();
  // One virtually scrolled list (L2-112): no Show more, and every card knows the total.
  expect(button('Show more')).toBeUndefined();
  expect(host.querySelector('li[aria-posinset="1"]')?.getAttribute('aria-setsize')).toBe('10');
  expect(host.querySelector('article')?.textContent).toContain('6:30 pm – 7:30 pm');
  expect(host.querySelector('article')?.textContent).toContain('Free');
  expect(host.querySelectorAll('article')[1].textContent).toContain('Check price');
  const input = host.querySelector<HTMLInputElement>('input[type=search]')!;
  input.value = 'tomorrow music for ages 6 and 8';
  input.dispatchEvent(new Event('input'));
  await view.whenStable();
  expect(host.querySelectorAll('article')).toHaveLength(0);
  expect(host.textContent).toContain('Nothing matches');
  button('Clear filters').click();
  await view.whenStable();
  expect(host.querySelector('li')?.getAttribute('aria-setsize')).toBe('10');
  button('Free only').click();
  await view.whenStable();
  expect(host.querySelectorAll('article')).toHaveLength(1);
  http.verify();
  view.destroy();
});

it('does not display broken or mismatched responses and retries a clean calendar', async () => {
  const { host, request, button, view } = start();
  request().flush({ ...calendar, days: 30 });
  await view.whenStable();
  expect(host.textContent).toContain('couldn’t load');
  button('Try again').click();
  TestBed.tick();
  request().flush({ ...calendar, events: [] });
  await view.whenStable();
  expect(host.querySelector('a')?.getAttribute('href')).toBe('/explore');
  expect(host.textContent).not.toMatch(/calendar/i);
  expect(host.querySelectorAll('article')).toHaveLength(0);
});

it('does not poll during an idle afternoon and restores the same search when someone returns', async () => {
  vi.useFakeTimers();
  try {
    const { view, request, host, http } = start();
    request().flush(calendar);
    await vi.advanceTimersByTimeAsync(50);
    TestBed.tick();
    const input = host.querySelector<HTMLInputElement>('input[type=search]')!;
    input.value = 'choir';
    input.dispatchEvent(new Event('input'));
    await vi.advanceTimersByTimeAsync(16 * 60_000);
    TestBed.tick();
    http.expectNone('/api/discovery?days=7');
    expect(host.querySelectorAll('article')).toHaveLength(1);
    await vi.advanceTimersByTimeAsync(3 * 60 * 60_000);
    TestBed.tick();
    http.expectNone('/api/discovery?days=7');
    expect(host.querySelectorAll('article')).toHaveLength(0);
    expect(host.textContent).toContain('Refresh outings');
    window.dispatchEvent(new Event('focus'));
    TestBed.tick();
    request().flush({ ...calendar, asOf: '2026-12-23T21:46:00-05:00' });
    await vi.advanceTimersByTimeAsync(50);
    TestBed.tick();
    expect(host.querySelector<HTMLInputElement>('input[type=search]')?.value).toBe('choir');
    expect(host.querySelectorAll('article')).toHaveLength(1);
    http.verify();
    view.destroy();
  } finally {
    vi.useRealTimers();
  }
});

// Acceptance Test
// Traces to: L2-110, L2-111
// Description: Sort by offers the price and occasion orders, reorders locally and names the order when collapsed.
it('reorders the same outings by price or occasion without another request', async () => {
  const { view, host, http, button, request } = start();
  request().flush({
    ...calendar,
    events: [
      { ...entry, title: 'Leisure swim', category: 'Swimming', price: 4 },
      { ...entry, title: 'Pottery', category: null, price: null },
      { ...entry, title: 'Winter festival concert', price: 25 },
      {
        ...entry,
        title: 'Leisure swim',
        category: 'Swimming',
        price: 4,
        start: '2026-12-25T10:00:00-05:00',
        end: null,
      },
    ],
  });
  await view.whenStable();
  const select = Array.from(host.querySelectorAll('label')).find((label) =>
    label.textContent.includes('Sort by'),
  )!.control as HTMLSelectElement;
  expect(Array.from(select.options, (option) => option.textContent.trim())).toEqual([
    'Variety',
    'One Per Day',
    'Soonest',
    'Closest',
    'Highest Price',
    'Lowest Price',
    'Memorable',
    'Casual',
  ]);
  const titles = () => Array.from(host.querySelectorAll('article h3'), (h) => h.textContent.trim());
  const choose = async (value: string) => {
    select.value = value;
    select.dispatchEvent(new Event('input'));
    select.dispatchEvent(new Event('change'));
    await view.whenStable();
  };
  await choose('price-high');
  expect(titles()).toEqual(['Winter festival concert', 'Leisure swim', 'Leisure swim', 'Pottery']);
  await choose('price-low');
  expect(titles()).toEqual(['Leisure swim', 'Leisure swim', 'Winter festival concert', 'Pottery']);
  await choose('memorable');
  expect(titles()).toEqual(['Winter festival concert', 'Pottery', 'Leisure swim', 'Leisure swim']);
  await choose('casual');
  expect(titles()).toEqual(['Leisure swim', 'Leisure swim', 'Pottery', 'Winter festival concert']);
  if (button('Filters').getAttribute('aria-expanded') === 'true') button('Filters').click();
  await view.whenStable();
  expect(host.querySelector('search')?.textContent).toContain('Casual');
  button('Clear filters').click();
  await view.whenStable();
  expect(select.value).toBe('variety');
  http.verify();
  view.destroy();
});

it('tells screen reader users that the OttRec credit links open in a new tab', async () => {
  const { view, host, http, request } = start();
  request().flush(calendar);
  await view.whenStable();
  const credited = {
    area: 'Ottawa',
    sources: ['OttRec'],
    failed: [],
    limited: [],
    events: [],
    days: 7,
    first: '2026-12-23',
    timeZone: 'America/Toronto',
    asOf: calendar.asOf,
    received: Date.now(),
    travel: 'walk',
    travelLimit: 15,
  } satisfies PublicCollection;
  (
    view.componentInstance as unknown as { external: WritableSignal<PublicCollection> }
  ).external.set(credited);
  await view.whenStable();
  const links = Array.from(host.querySelectorAll<HTMLAnchorElement>('.ottawa-credit a'));
  expect(links.map((a) => a.textContent.replace(/\s+/g, ' ').trim())).toEqual([
    'OttRec (opens in a new tab)',
    'https://github.com/ottrec/scraper (opens in a new tab)',
    'https://ottawa.ca/en/recreation-and-parks/facilities/place-listing (opens in a new tab)',
  ]);
  for (const a of links) {
    expect(a.target).toBe('_blank');
    expect(a.rel).toBe('noopener noreferrer');
  }
  http.verify();
  view.destroy();
});
