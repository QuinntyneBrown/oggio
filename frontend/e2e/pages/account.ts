import { AppScreen } from './app-screen';

/** My Account, at /account: who is signed in with Google, and Sign out. */
export class AccountPage extends AppScreen {
  readonly path = '/account';

  get email() {
    return this.main.locator('.account-header__email');
  }
  /** The round picture beside the name: Google's photo over the first letter of the name. */
  get avatar() {
    return this.main.locator('.account-avatar');
  }
  section(name: 'Sign-in' | 'Sign out') {
    return this.page.getByRole('region', { name, exact: true });
  }
  /** The one row of the Sign-in section. */
  get google() {
    return this.section('Sign-in').getByRole('listitem');
  }
  get manage() {
    return this.link('Manage on Google (opens in a new tab)');
  }
  /** Sign out, whatever it reads while it waits. */
  get signOut() {
    return this.page.getByRole('button', { name: /^Sign(ing)? out/ });
  }
  get tryAgain() {
    return this.button('Try again');
  }
}
