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
  /** The tracks for the lead pick and the side column, as the browser sizes them. */
  columns() {
    return this.page.locator('.today-grid').evaluate((grid) => {
      const { gridTemplateColumns, columnGap } = getComputedStyle(grid);
      const [lead, side = 0] = gridTemplateColumns.split(' ').map(parseFloat);
      const aside = grid.querySelector('.side-col')!.getBoundingClientRect();
      const whole = grid.getBoundingClientRect();
      return {
        width: whole.width,
        lead,
        gap: parseFloat(columnGap),
        side,
        /** The side column fills its track beside the lead. */
        sideBySide: side > 0 && Math.abs(aside.width - side) < 1 && aside.right <= whole.right + 1,
      };
    });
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
