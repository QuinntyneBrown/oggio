import { TodayCarouselsPage } from './today-carousels';

/** One carousel's own page. */
export class TodayCarouselPage extends TodayCarouselsPage {
  readonly pending = this.page.getByRole('region', { name: 'Finding events' });
  readonly events = this.main.getByRole('list').locator('og-carousel-card a[href^="/e/"]');
  readonly back = this.main.getByRole('link', { name: 'Today', exact: true });
  readonly backToToday = this.link('Back to Today');

  visit(slug: string) {
    return this.page.goto('/today/carousels/' + slug);
  }
  /** How many cards stand side by side in the first line of the grid. */
  columns() {
    return this.events.evaluateAll((cards) => {
      const first = cards[0].getBoundingClientRect().top;
      return cards.filter((card) => card.getBoundingClientRect().top === first).length;
    });
  }
  scrolled() {
    return this.page.evaluate(() => window.scrollY);
  }
  goBack() {
    return this.page.goBack();
  }
}
