import type { Page, Route } from '@playwright/test';
import { Screen } from './screen';

/** Sign-up and sign-in for an optional family account, at /sign-up and /sign-in. */
export class SignInPage extends Screen {
  /** Every body posted to start an attempt. */
  readonly starts: unknown[] = [];
  /** How many times the page asked to forget the identity that was waiting (L2-157). */
  discards = 0;

  constructor(page: Page) {
    super(page);
  }

  /** Answers the page's own calls. `start` decides what a new attempt gets back. */
  async serve({
    configured = true,
    pendingEmail = null as string | null,
    start = (route: Route) => route.fulfill({ json: { url: '/sign-in?state=cancelled' } }),
  } = {}) {
    await this.page.route('**/api/home-pick', (route) => route.fulfill({ status: 204 }));
    await this.page.route('**/api/auth/state', (route) =>
      route.fulfill({ json: { configured, pendingEmail } }),
    );
    await this.page.route('**/api/auth/pending/discard', (route) => {
      this.discards++;
      return route.fulfill({ status: 204 });
    });
    await this.page.route('**/api/auth/google/start', (route) => {
      this.starts.push(route.request().postDataJSON());
      return start(route);
    });
  }
  open(mode: 'sign-in' | 'sign-up' = 'sign-in', query = '') {
    return this.page.goto('/' + mode + query);
  }
  /** The one Google button of the usual page, whatever it reads at the moment. */
  get google() {
    return this.page.locator('.auth__actions').getByRole('button').last();
  }
  get accept() {
    return this.page.getByRole('button', { name: /^Sign up with .+@/ });
  }
  get back() {
    return this.button('Back');
  }
  get home() {
    return this.link('Back to oggio.app');
  }
  get lead() {
    return this.page.locator('.auth__lead');
  }
  get switchPrompt() {
    return this.page.locator('.auth__switch');
  }
  get privacyLine() {
    return this.page.locator('.auth__note');
  }
  get agreement() {
    return this.page.locator('.auth__legal');
  }
  get terms() {
    return this.link('terms (opens in a new tab)');
  }
  get privacy() {
    return this.link('privacy policy (opens in a new tab)');
  }
  get aside() {
    return this.page.locator('.auth__aside');
  }
}
