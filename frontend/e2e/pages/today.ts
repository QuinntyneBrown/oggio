import { expect } from '@playwright/test';
import { AppScreen } from './app-screen';

/** Today: the daily picks, their reasons, the plan controls and notices. */
export class TodayPage extends AppScreen {
  readonly path = '/today';

  /** Idle loading can insert a skeleton after the picks appear, shifting the end of the page. */
  async waitForCarouselLayout() {
    const rows = this.page.locator('og-today-carousels');
    await expect(rows).toBeAttached();
    await expect(rows.getByRole('group', { name: 'Finding more for today' })).toHaveCount(0);
  }

  /** Either ranked pick, named by title. */
  pick(title: string) {
    return this.page.getByRole('article', { name: title });
  }
  get picks() {
    return this.page.getByRole('article');
  }
  get art() {
    return this.page.locator('og-pick-art');
  }
  get alternative() {
    return this.picks.nth(1);
  }
  get preview() {
    return this.page.getByRole('region', { name: 'Coming up' });
  }
  get loading() {
    return this.page.getByRole('region', { name: "Finding today's picks" });
  }
  listing(title: string) {
    return this.link(`See the listing for ${title} (opens in a new tab)`);
  }
  saveEvent(title: string, action = 'Save event') {
    return this.pick(title).getByRole('button', { name: action + ' for ' + title, exact: true });
  }
  planToggle(title: string) {
    return this.pick(title).locator('button[aria-pressed]');
  }
  /** The quiet-day link to tomorrow's outing in Ahead. */
  get tomorrow() {
    return this.main.getByRole('link', { name: /^Tomorrow looks good/ });
  }
  get seeWeek() {
    return this.link('See week');
  }
  get dismiss() {
    return this.button('Dismiss');
  }
  get ok() {
    return this.button('OK');
  }
  get rephrase() {
    return this.picks.first().getByRole('button', { name: 'Rephrase on this device' });
  }
  get tryAgain() {
    return this.button('Try again');
  }
}
