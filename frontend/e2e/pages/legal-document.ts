import { Screen } from './screen';

export class LegalDocument extends Screen {
  async open(path: '/terms' | '/privacy') {
    await this.page.goto(path);
  }

  get dataTables() {
    return this.main.getByRole('table');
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
