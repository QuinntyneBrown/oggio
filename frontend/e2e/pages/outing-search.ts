import type { Page } from '@playwright/test';
import { cutOptions } from './screen';

/** Find outings inside Ahead: the search box, its filters, what they found and the results. */
export class OutingSearch {
  constructor(readonly page: Page) {}

  get box() {
    return this.page.getByRole('searchbox', { name: 'Search outings' });
  }
  get filters() {
    return this.page.getByRole('button', { name: 'Filters', exact: true });
  }
  get choices() {
    return this.page.getByRole('search').getByRole('combobox');
  }
  get day() {
    return this.page.getByRole('combobox', { name: 'Day' });
  }
  get time() {
    return this.page.getByRole('combobox', { name: 'Time' });
  }
  get sort() {
    return this.page.getByRole('combobox', { name: 'Sort by' });
  }
  /** The filters and order still applied, shown while the filters are closed. */
  get applied() {
    return this.page.locator('search > p, .applied').filter({ hasNotText: 'on this device' });
  }
  /** How many outings matched, and why some did not. */
  get outcome() {
    return this.page.locator('.outcome');
  }
  get results() {
    return this.page.getByRole('list', { name: 'Outing results' }).getByRole('listitem');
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
