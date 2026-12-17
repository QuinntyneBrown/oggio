import type { Page, Route } from '@playwright/test';
import { Screen } from './screen';

export const pendingVersion = 'A'.repeat(64);

interface SignInOptions {
  configured?: boolean;
  pendingEmail?: string | null;
  version?: string | null;
  pendingExpiresInMs?: number | null;
  start?: (route: Route) => Promise<void>;
}

/** Sign-up and sign-in for an optional family account, at /sign-up and /sign-in. */
export class SignInPage extends Screen {
  /** Every body posted to start an attempt. */
  readonly starts: unknown[] = [];
  /** Each request to forget the identity waiting for this tab (L2-157). */
  readonly discarded: unknown[] = [];
  get discards() {
    return this.discarded.length;
  }

  constructor(page: Page) {
    super(page);
  }

  /** Answers the page's own calls. `start` decides what a new attempt gets back. */
  async serve({
    configured = true,
    pendingEmail = null,
    version = pendingEmail ? pendingVersion : null,
    pendingExpiresInMs = pendingEmail ? 600_000 : null,
    start = (route: Route) => route.fulfill({ json: { url: '/sign-in?state=cancelled' } }),
  }: SignInOptions = {}) {
    await this.page.route('**/api/home-pick', (route) => route.fulfill({ status: 204 }));
    await this.page.route('**/api/auth/state', (route) =>
      route.fulfill({
        json: { configured, pendingEmail, pendingExpiresInMs, pendingVersion: version },
      }),
    );
    await this.page.route('**/api/auth/pending/discard', (route) => {
      this.discarded.push(route.request().postDataJSON());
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
  get header() {
    return this.page.getByRole('banner');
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
