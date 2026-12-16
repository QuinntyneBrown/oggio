import type { Page } from '@playwright/test';
import { Screen } from './screen';

/** The tab bar on phones that becomes the header's pills from 768 px. */
export class PrimaryNav {
  constructor(readonly page: Page) {}

  get root() {
    return this.page.getByRole('navigation', { name: 'Primary' });
  }
  get tabs() {
    return this.root.getByRole('link');
  }
  tab(name: 'Today' | 'Ahead' | 'Plans' | 'Household') {
    return this.root.getByRole('link', { name, exact: true });
  }
  /** The removed sidebar. No app page should have one. */
  get rail() {
    return this.page.getByRole('complementary');
  }
  /** The household line and appearance switch below the page, from 768 px. */
  get footer() {
    return this.page.getByRole('contentinfo');
  }
  get brand() {
    return this.page.getByRole('link', { name: /^Oggio(, Today)?$/ });
  }
  get skipLink() {
    return this.page.getByRole('link', { name: 'Skip to content', exact: true });
  }
  get content() {
    return this.page.locator('#content');
  }
}

/** A screen in the finished app, opened from the primary navigation or its own path. */
export abstract class AppScreen extends Screen {
  abstract readonly path: string;
  readonly nav: PrimaryNav;

  constructor(page: Page) {
    super(page);
    this.nav = new PrimaryNav(page);
  }

  open() {
    return this.page.goto(this.path);
  }
  /** The avatar that leads to My Account. Only a signed-in family has one. */
  get accountEntry() {
    return this.page.getByRole('link', { name: 'My account', exact: true });
  }
  /** The circle of the entry as drawn: the avatar, or its placeholder while the account is read. */
  get accountAvatar() {
    return this.page.locator('og-account-entry .account-avatar').filter({ visible: true });
  }

  /** Reserve room at the bottom edge, as an iPhone does for its home bar. */
  async setSafeArea(bottom: number) {
    const session = await this.page.context().newCDPSession(this.page);
    await session.send('Emulation.setSafeAreaInsetsOverride', { insets: { bottom } });
  }
  /** The open message, such as "Plan added". */
  get message() {
    return this.page.locator('.toast');
  }
  /** Links, buttons and fields in the page, without the tabs or the message. */
  get actions() {
    return this.nav.content
      .locator('a[href], button:enabled, input:enabled, select, summary')
      .filter({ visible: true });
  }
  /** The bottom edge of the last thing drawn in the page, in view coordinates. */
  contentEnd() {
    return this.nav.content.evaluate((content) =>
      Math.max(
        ...Array.from(content.querySelectorAll<HTMLElement>('*'))
          .filter((el) => !el.childElementCount && !el.closest('og-toast') && el.checkVisibility())
          .map((el) => el.getBoundingClientRect().bottom),
      ),
    );
  }
  scrollToEnd() {
    return this.page.evaluate(() => scrollTo(0, document.documentElement.scrollHeight));
  }
  /** Where the phone tab bar, its links and their labels are drawn. */
  tabBar() {
    return this.page.locator('.bottom-nav').evaluate((bar) => {
      const links = Array.from(bar.querySelectorAll('a'));
      return {
        top: bar.getBoundingClientRect().top,
        bottom: bar.getBoundingClientRect().bottom,
        linksEnd: Math.max(...links.map((link) => link.getBoundingClientRect().bottom)),
        labels: links.map((link) => getComputedStyle(link).fontSize),
      };
    });
  }
}
