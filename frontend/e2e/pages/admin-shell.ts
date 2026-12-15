import { AdminPage } from './admin';

type Destination = 'Events' | 'Home page' | 'Admins';
type Theme = 'Auto' | 'Light' | 'Dark';

export class AdminShell extends AdminPage {
  readonly navigation = this.page.getByRole('navigation', { name: 'Admin' });
  readonly account = this.page.getByRole('button', { name: /^Account / });
  readonly accountPanel = this.page.locator('#account-panel');
  readonly email = this.accountPanel.locator('strong');
  readonly signOutButton = this.button('Sign out');
  readonly document = this.page.locator('html');
  readonly skip = this.link('Skip to content');

  destination(label: Destination) {
    return this.navigation.getByRole('link', { name: label, exact: true });
  }
  navigate(label: Destination) {
    return this.destination(label).click();
  }
  openAccount() {
    return this.account.click();
  }
  signOut() {
    return this.signOutButton.click();
  }
  setTheme(theme: Theme) {
    return this.radio(theme).check();
  }
}
