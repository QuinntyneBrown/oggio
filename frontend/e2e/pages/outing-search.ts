import type { Page } from '@playwright/test';
import { cutOptions } from './screen';

/**
 * The search box, its filters, what they found and the results. Ahead searches a household's
 * outings. Explore searches every event in an area.
 */
export class OutingSearch {
  constructor(
    readonly page: Page,
    readonly kind: 'outing' | 'event' = 'outing',
  ) {}

  get box() {
    return this.page.getByRole('searchbox', { name: `Search ${this.kind}s` });
  }
  get filters() {
    return this.page.getByRole('button', { name: 'Filters', exact: true });
  }
  get choices() {
    return this.page.getByRole('search').getByRole('combobox');
  }
  /** A date field. Fill it with an ISO date, such as 2027-02-16. */
  get day() {
    return this.page.getByRole('search').getByLabel('Day', { exact: true });
  }
  get time() {
    return this.page.getByRole('combobox', { name: 'Time' });
  }
  get sort() {
    return this.page.getByRole('combobox', { name: 'Sort by' });
  }
  /** The filters and order still applied, shown while the filters are closed. */
  get applied() {
    return this.page.locator('search > p');
  }
  /** How many matched, and why some did not. */
  get outcome() {
    return this.page.locator('.outcome');
  }
  get results() {
    const name = this.kind === 'event' ? 'Event results' : 'Outing results';
    return this.page.getByRole('list', { name }).getByRole('listitem');
  }
  /** Options of any filter too long for their box once chosen. */
  cutChoices() {
    return cutOptions(this.choices);
  }
  /** Where keyboard focus is in the results, and any part of it out of view or covered. */
  focusedResult() {
    return this.page.evaluate(async () => {
      await new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done)));
      const active = document.activeElement!;
      const box = active.getClientRects()[0];
      const at = (x: number, y: number) => active.contains(document.elementFromPoint(x, y));
      const middle = (box.left + box.right) / 2;
      const ends = { top: box.top + 4, bottom: box.bottom - 4 };
      return {
        position: Number(active.closest('[data-position]')?.getAttribute('data-position')),
        hidden: Object.entries(ends)
          .filter(([, y]) => !at(middle, y))
          .map(([end]) => end),
      };
    });
  }
}
