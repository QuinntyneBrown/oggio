// Acceptance Test
// Traces to: L2-112
// Description: Results render only the rows near the screen, announce each position and reach the last outing.
import { TestBed } from '@angular/core/testing';
import type { SearchEvent } from '../search/event-index';
import { SearchResults } from './search-results';

const base = {
  venue: 'Hall',
  url: 'https://arts.example/event',
  start: '2026-12-24T18:30:00-05:00',
  end: '2026-12-24T19:30:00-05:00',
  minutes: 10,
  price: 0,
  category: 'Music',
  interests: [],
  audience: 'All ages',
  minAge: null,
  maxAge: null,
  provider: 'Library',
  verifiedToday: false,
  confidence: 'Likely',
} as unknown as SearchEvent;
const events = Array.from({ length: 200 }, (_, i) => ({ ...base, title: 'Outing ' + i }));
const ids = events.map((_, i) => i);

function start(count = 200) {
  const view = TestBed.createComponent(SearchResults);
  view.componentRef.setInput('events', events);
  view.componentRef.setInput('ids', ids.slice(0, count));
  view.componentRef.setInput('label', 'Outing results');
  view.componentRef.setInput('today', '2026-12-23');
  view.componentRef.setInput('travel', 'drive');
  const host: HTMLElement = view.nativeElement;
  const list = () => host.querySelector('ol')!;
  const titles = () => Array.from(host.querySelectorAll('h3'), (h) => h.textContent.trim());
  /** Heights of the spacers that stand in for rows not in the page, in order. */
  const spacers = () =>
    Array.from(host.querySelectorAll<HTMLElement>('li.spacer'), (li) =>
      parseFloat(li.style.height),
    );
  const first = () => host.querySelector('li.spacer') === list().firstElementChild;
  return { view, host, list, titles, spacers, first };
}

/** jsdom has no layout: give every card a height and place the list as if the page scrolled. */
type RowHeight = (position: number) => number;
function layout(list: HTMLElement, top: number, height: RowHeight = () => 300) {
  vi.spyOn(list, 'getBoundingClientRect').mockReturnValue({ top } as DOMRect);
  vi.spyOn(HTMLLIElement.prototype, 'getBoundingClientRect').mockImplementation(function (
    this: HTMLLIElement,
  ) {
    return { height: height(Number(this.dataset['position'])) } as DOMRect;
  });
}

// Run frame callbacks at once, so these tests never wait on a real (or faked) animation frame.
beforeEach(() => {
  vi.spyOn(window, 'requestAnimationFrame').mockImplementation((callback) => {
    callback(0);
    return 0;
  });
});
afterEach(() => vi.restoreAllMocks());

/** Scroll and resize work is coalesced into one animation frame. */
async function settle(view: { whenStable(): Promise<unknown> }, type: 'scroll' | 'resize') {
  (type === 'scroll' ? document : window).dispatchEvent(new Event(type));
  await view.whenStable();
}

it('renders only the rows near the screen, with no Show more button, and reserves the rest', async () => {
  const { view, host, list, titles, spacers, first } = start();
  layout(list(), 0);
  await view.whenStable();
  await settle(view, 'resize');
  // Each row's score opens its breakdown. There is no other button, such as Show more.
  expect(host.querySelector('button:not(og-event-score button)')).toBeNull();
  expect(host.textContent).not.toContain('Show more');
  const rendered = titles().length;
  expect(rendered).toBeGreaterThan(0);
  expect(rendered).toBeLessThanOrEqual(20);
  expect(titles()[0]).toBe('Outing 0');
  // 200 rows of 300 px with 16 px gaps: one spacer stands in for every row below the window.
  expect(spacers()).toEqual([(200 - rendered) * 316 - 16]);
  expect(first()).toBe(false);
});

it('announces each position against the whole list', async () => {
  const { view, host, list } = start();
  layout(list(), 0);
  await view.whenStable();
  const first = host.querySelector('li')!;
  expect(first.getAttribute('aria-posinset')).toBe('1');
  expect(first.getAttribute('aria-setsize')).toBe('200');
});

it('moves the window as the page scrolls and reaches the last outing', async () => {
  const { view, host, list, titles, spacers, first } = start();
  layout(list(), 0);
  await view.whenStable();
  vi.mocked(list().getBoundingClientRect).mockReturnValue({ top: -316 * 100 } as DOMRect);
  await settle(view, 'scroll');
  expect(titles()).toContain('Outing 100');
  expect(titles()).not.toContain('Outing 0');
  expect(first()).toBe(true);
  expect(spacers()[0]).toBe(316 * Number(titles()[0].split(' ')[1]) - 16);
  expect(host.querySelector('li[data-position]')!.getAttribute('aria-posinset')).toBe(
    String(Number(titles()[0].split(' ')[1]) + 1),
  );
  vi.mocked(list().getBoundingClientRect).mockReturnValue({ top: -316 * 200 } as DOMRect);
  await settle(view, 'scroll');
  expect(titles().at(-1)).toBe('Outing 199');
  expect(list().lastElementChild?.classList.contains('spacer')).toBe(false);
});

it('does not move the page when cards further down are taller', async () => {
  const { view, list, titles, spacers } = start();
  layout(list(), 0, (position) => (position > 50 ? 340 : 300));
  await view.whenStable();
  vi.mocked(list().getBoundingClientRect).mockReturnValue({ top: -316 * 100 } as DOMRect);
  await settle(view, 'scroll');
  await settle(view, 'scroll');
  // Nobody has seen the rows above, so they keep the height first assumed for them.
  expect(spacers()[0]).toBe(316 * Number(titles()[0].split(' ')[1]) - 16);
});

it('keeps a focused card in the page when it scrolls away', async () => {
  const { view, host, list, titles, spacers } = start();
  layout(list(), 0);
  await view.whenStable();
  const link = host.querySelector<HTMLElement>('li a')!;
  link.focus();
  link.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));
  vi.mocked(list().getBoundingClientRect).mockReturnValue({ top: -316 * 150 } as DOMRect);
  await settle(view, 'scroll');
  expect(titles()).toContain('Outing 0');
  expect(titles()).toContain('Outing 150');
  // The focused row's neighbour stays too, so Tab reaches the next card in order.
  expect(titles()).toContain('Outing 1');
  expect(titles()).not.toContain('Outing 2');
  expect(titles().length).toBeLessThanOrEqual(20);
  expect(spacers()).toHaveLength(2);
  expect(document.activeElement).toBe(link);
  link.dispatchEvent(new FocusEvent('focusout', { bubbles: true, relatedTarget: document.body }));
  await view.whenStable();
  expect(titles()).not.toContain('Outing 0');
});

it('renders every outing of a short list', async () => {
  const { view, list, titles, spacers } = start(3);
  layout(list(), 0);
  await view.whenStable();
  expect(titles()).toEqual(['Outing 0', 'Outing 1', 'Outing 2']);
  expect(spacers()).toEqual([]);
});
