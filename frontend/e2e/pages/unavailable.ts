import { Screen } from './screen';

/** Shown when the household cannot be loaded or created. */
export class UnavailablePage extends Screen {
  readonly path = '/unavailable';

  readonly art = this.page.getByRole('img', { name: /^A kite caught in a tree/ });

  get headline() {
    return this.heading('We couldn’t load your family’s plans.');
  }
  get message() {
    return this.text('Check your connection and try again.');
  }
  get tryAgain() {
    return this.link('Try again');
  }
}
