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
  /** A strip's ⋯, which opens everything not on the strip (L2-237). */
  more(title: string) {
    return this.page.getByRole('button', { name: 'More for ' + title, exact: true });
  }
  /** The open popup: the reason and the check, then the menu of actions. */
  menu(title: string) {
    return this.pick(title).locator('.menu');
  }
  /** Opens a pick's menu unless it is open already. */
  async openMenu(title: string) {
    // Let a menu that an item just closed finish rendering before asking whether it is open.
    await this.page.evaluate(() => new Promise((done) => requestAnimationFrame(done)));
    if ((await this.more(title).getAttribute('aria-expanded')) !== 'true')
      await this.more(title).click();
    await expect(this.menu(title)).toBeVisible();
    return this.menu(title);
  }
  /** In the pick's menu: open it first with `openMenu`. */
  listing(title: string) {
    return this.page.getByRole('menuitem', {
      name: `See the listing for ${title} (opens in a new tab)`,
      exact: true,
    });
  }
  /** In the pick's menu: open it first with `openMenu`. */
  saveEvent(title: string, action = 'Save event') {
    return this.menu(title).getByRole('menuitem', { name: action, exact: true });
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
  /** In the first pick's menu: open it first with `openMenu`. */
  get rephrase() {
    return this.page.getByRole('menuitem', { name: 'Rephrase on this device' }).first();
  }
  get tryAgain() {
    return this.button('Try again');
  }
}
