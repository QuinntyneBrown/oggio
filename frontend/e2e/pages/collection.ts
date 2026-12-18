import { AppScreen } from './app-screen';
import { collection, collectionSlug } from '../fixtures/collection';

/** A collection's public page: its hero, sections, states and share sheet (L2-332 to L2-334). */
export class CollectionPage extends AppScreen {
  readonly path = '/c/' + collectionSlug;
  readonly header = this.page.getByRole('banner');
  readonly getPicks = this.header.getByRole('link', { name: 'Get your picks' });
  readonly today = this.header.getByRole('link', { name: 'Today', exact: true });
  readonly hero = this.page.locator('og-collection-hero');
  readonly picture = this.hero.locator('img');
  readonly band = this.hero.locator('.band');
  /** The label of a hero made with AI (L2-367). */
  readonly illustration = this.hero.locator('og-illustration-label');
  readonly count = this.hero.locator('.count');
  readonly tagline = this.hero.locator('.tagline');
  readonly intro = this.page.locator('.intro');
  readonly share = this.intro.getByRole('button', { name: 'Share' });
  readonly pick = this.main.getByRole('region', { name: 'Paddle a canoe: first try' });
  readonly carousel = this.main.getByRole('region', { name: 'Everything in this collection' });
  readonly cards = this.carousel.getByRole('listitem');
  readonly advice = this.main.getByRole('region', { name: 'Before you go' });
  readonly foot = this.page.getByRole('contentinfo');
  readonly sheet = this.page.getByRole('dialog', { name: 'Share this collection' });

  serve(answer: object | number = collection, slug = collectionSlug) {
    return this.page.route('**/api/collections/' + slug, (route) =>
      typeof answer === 'number'
        ? route.fulfill({ status: answer, body: '' })
        : route.fulfill({ json: answer }),
    );
  }
  visit(slug = collectionSlug) {
    return this.page.goto('/c/' + slug);
  }
  sidewaysScroll() {
    return this.page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    );
  }
}
