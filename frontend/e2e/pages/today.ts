import { AppScreen } from './app-screen';

/** Today: the daily picks, their reasons, the week preview and notices. */
export class TodayPage extends AppScreen {
  readonly path = '/today';

  /** The lead pick or the compact second option, named by title. */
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
    return this.page.getByRole('region', { name: 'Also good today' });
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
  /** The quiet-day link to tomorrow's outing in Ahead. */
  get tomorrow() {
    return this.main.getByRole('link', { name: /^Tomorrow looks good/ });
  }
  get wholeWeek() {
    return this.link('Whole week →');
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
    return this.button('Rephrase on this device');
  }
  get tryAgain() {
    return this.button('Try again');
  }
}
