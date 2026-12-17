import { AppScreen } from './app-screen';

/** My Account, at /account: who is signed in with Google, and Sign out. */
export class AccountPage extends AppScreen {
  readonly path = '/account';

  get signedInDevices() {
    return this.page.getByRole('list', { name: 'Signed in on' }).getByRole('listitem');
  }

  get notifications() {
    return this.page.getByRole('switch', { name: 'Notifications on this device' });
  }
  async pushState() {
    return this.page.evaluate(async () => {
      const worker = await navigator.serviceWorker.getRegistration();
      return {
        worker: !!worker,
        subscribed: !!(await worker?.pushManager.getSubscription()),
      };
    });
  }
  async changeNotifications(method: 'PUT' | 'DELETE') {
    const response = this.page.waitForResponse(
      (r) => r.url().endsWith('/api/account/push-subscription') && r.request().method() === method,
      { timeout: 45000 },
    );
    await this.notifications.press('Space');
    return (await response).status();
  }

  get email() {
    return this.main.locator('.account-header__email');
  }
  /** The round picture beside the name: Google's photo over the first letter of the name. */
  get avatar() {
    return this.main.locator('.account-avatar');
  }
  section(name: 'Sign-in' | 'Signed in on' | 'Sign out') {
    return this.page.getByRole('region', { name, exact: true });
  }
  /** The one row of the Sign-in section. */
  get google() {
    return this.section('Sign-in').getByRole('listitem').filter({ hasText: 'Google' });
  }
  get googleTile() {
    return this.google.locator('.setting-row__icon');
  }
  get googleDetails() {
    return this.google.locator('.setting-row__text');
  }
  get manage() {
    return this.link('Manage on Google (opens in a new tab)');
  }
  /** Sign out, whatever it reads while it waits. */
  get signOut() {
    return this.page.getByRole('button', { name: /^Sign(ing)? out…?$/ });
  }
  get tryAgain() {
    return this.button('Try again');
  }
  /** Chromium keeps automated tabs visible, so send the same visibility signals as a tab switch. */
  async visibility(state: 'hidden' | 'visible') {
    await this.page.evaluate((visibilityState) => {
      Object.defineProperty(document, 'visibilityState', {
        value: visibilityState,
        configurable: true,
      });
      document.dispatchEvent(new Event('visibilitychange'));
    }, state);
  }
  async cached(event: 'pagehide' | 'pageshow') {
    await this.page.evaluate((type) => {
      window.dispatchEvent(new PageTransitionEvent(type, { persisted: true }));
    }, event);
  }
}
