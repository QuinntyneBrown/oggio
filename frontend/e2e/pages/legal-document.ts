import { Screen } from './screen';

export class LegalDocument extends Screen {
  async open(path: '/terms' | '/privacy') {
    await this.page.goto(path);
  }

  get dataTables() {
    return this.main.getByRole('table');
  }

  get sections() {
    return this.main.getByRole('heading', { level: 2 });
  }

  /** Items of a list written with dashes, which carry no number. */
  get bullets() {
    return this.main.locator('ul > li');
  }

  get steps() {
    return this.main.locator('ol > li');
  }

  async hasOverflow() {
    return this.page.evaluate(() => document.documentElement.scrollWidth > innerWidth);
  }

  async documentLinks() {
    return this.main
      .getByRole('link')
      .evaluateAll((links) => links.map((link) => link.getAttribute('href')));
  }
}
