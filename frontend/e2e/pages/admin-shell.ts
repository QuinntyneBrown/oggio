import { expect } from '@playwright/test';
import { AdminPage } from './admin';

type Destination =
  'Events' | 'Sources' | 'Carousels' | 'Collections' | 'Restaurants' | 'Home page' | 'Admins';
type Theme = 'Auto' | 'Light' | 'Dark';

export class AdminShell extends AdminPage {
  readonly navigation = this.page.getByRole('navigation', { name: 'Admin' });
  readonly destinations = this.navigation.getByRole('link');
  readonly current = this.navigation.locator('[aria-current="page"]');
  readonly account = this.page.getByRole('button', { name: /^Account / });
  readonly accountPanel = this.page.locator('#account-panel');
  readonly email = this.accountPanel.locator('strong');
  readonly signOutButton = this.button('Sign out');
  readonly document = this.page.locator('html');
  readonly skip = this.link('Skip to content');

  readonly brand = this.page
    .getByRole('complementary')
    .getByRole('img', { name: 'Oggio', exact: true });
  readonly badge = this.text('Admin');
  readonly appearance = this.page.getByRole('radiogroup', { name: 'Appearance' });
  readonly accountAppearance = this.accountPanel.getByRole('radiogroup', { name: 'Appearance' });

  /** The family app runs on its own origin, as it does in production. */
  openFamilySite() {
    return this.page.goto(`http://127.0.0.1:${process.env['FAMILY_PORT'] ?? 4782}/`);
  }
  /** The rendered heading colour shows which palette is in use. */
  headingColour() {
    return this.title.evaluate((heading) => getComputedStyle(heading).color);
  }
  signOutByKeyboard() {
    return this.signOutButton.press('Enter');
  }
  navigateByKeyboard(label: Destination) {
    return this.destination(label).press('Enter');
  }

  /** A short phone screen, so the event list scrolls. */
  async fitShort(width: number) {
    await this.page.setViewportSize({ width, height: 480 });
  }
  async scrollToBottom() {
    await this.page.evaluate(() => window.scrollTo(0, document.documentElement.scrollHeight));
    await expect.poll(() => this.page.evaluate(() => window.scrollY)).toBeGreaterThan(0);
  }
  /** Where the bar holding the brand and account sits, measured from the top of the screen. */
  topBarTop() {
    return this.page.getByRole('complementary').evaluate((bar) => bar.getBoundingClientRect().top);
  }

  goBack() {
    return this.page.goBack();
  }
  goForward() {
    return this.page.goForward();
  }
  tab() {
    return this.page.keyboard.press('Tab');
  }
  skipToContent() {
    return this.skip.press('Enter');
  }
  openAccountByKeyboard() {
    return this.account.press('Enter');
  }
  dismissAccount() {
    return this.page.keyboard.press('Escape');
  }
  clickOutsideAccount() {
    return this.brand.click();
  }
  nextTheme(theme: Theme) {
    return this.radio(theme).press('ArrowRight');
  }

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
