import { AppScreen } from './app-screen';
import { eventId, eventSlug, type EventAnswer } from '../fixtures/event';
import { suggestions, type SimilarItem } from '../fixtures/similar';

/** An event's public page: its facts, actions, states and share sheet (L2-293 to L2-302). */
export class EventPage extends AppScreen {
  readonly path = '/e/' + eventSlug;
  readonly kicker = this.page.locator('.event-kicker');
  readonly summary = this.page.locator('.event-summary');
  readonly shared = this.main.locator('.event-shared');
  readonly facts = this.main.locator('dl');
  readonly banner = this.main.getByRole('status').filter({ hasText: /\S/ });
  readonly gallery = this.page.locator('.photo-gallery');
  readonly cover = this.gallery.locator('.photo-gallery__main');
  readonly thumbs = this.gallery.getByRole('button');
  /** The label of a picture made with AI (L2-367). */
  readonly illustration = this.gallery.locator('og-illustration-label');
  readonly bar = this.page.locator('.action-bar');
  readonly barShare = this.button('Share this event');
  readonly share = this.button('Share');
  readonly calendar = this.main.getByRole('link', { name: /^(Add to calendar|Calendar)$/ });
  readonly directions = this.link('Directions (opens in a new tab)');
  readonly side = this.page.getByRole('complementary', { name: 'About this page' });
  readonly sheet = this.page.getByRole('dialog', { name: 'Share this event' });
  readonly linkField = this.sheet.getByLabel('Link');
  readonly copy = this.sheet.getByRole('button', { name: /^Cop(y|ied)$/ });
  readonly back = this.main.getByRole('link', { name: 'Back', exact: true });
  readonly signIn = this.link('Sign in');
  readonly getPicks = this.link('Get your picks');
  /** "You may also like" (L2-320). */
  readonly similar = this.section('You may also like');
  readonly cards = this.similar.getByRole('link');
  readonly scrollBack = this.similar.getByRole('button', { name: 'Scroll back', exact: true });
  readonly scrollOn = this.similar.getByRole('button', { name: 'Scroll on', exact: true });
  readonly wordmark = this.link('Oggio, Welcome');

  /** Answer the public endpoint for the fixture's event. */
  serve(answer: EventAnswer | number, id = eventId) {
    return this.page.route('**/api/events/' + id, (route) =>
      typeof answer === 'number'
        ? route.fulfill({ status: answer })
        : route.fulfill({ json: answer }),
    );
  }
  /** Answer the event's recommendations (L2-344). */
  serveSimilar(items: SimilarItem[], id = eventId) {
    return this.page.route('**/api/events/' + id + '/recommendations', (route) =>
      route.fulfill({ json: suggestions(items, id) }),
    );
  }
  /** Answer the household's own fit: a body, or a bare status. */
  serveFit(answer: object | number, id = eventId) {
    return this.page.route('**/api/events/' + id + '/fit', (route) =>
      typeof answer === 'number'
        ? route.fulfill({ status: answer })
        : route.fulfill({ json: answer }),
    );
  }
  /** Answer who shared the link (L2-289). */
  serveSender(name: string) {
    return this.page.route('**/api/event-pages/*/sender?token=*', (route) =>
      route.fulfill({ json: { name } }),
    );
  }
  visit(slug = eventSlug) {
    return this.page.goto('/e/' + slug);
  }
  /** Each fact as "term: value", in order. */
  factRows() {
    return this.facts.locator('.fact-list__row').evaluateAll((rows) =>
      rows.map(
        (row) =>
          row.querySelector('dt')!.textContent!.trim() +
          ': ' +
          Array.from(row.querySelector('dd')!.childNodes, (node) => node.textContent!.trim())
            .filter(Boolean)
            .join(' | '),
      ),
    );
  }
  headings(level: number) {
    return this.main.getByRole('heading', { level }).allTextContents();
  }
  panel(name: string) {
    return this.side.getByRole('region', { name, exact: true });
  }
  section(name: string) {
    return this.main.getByRole('region', { name, exact: true });
  }
  /** The main action: the organiser's listing. */
  action(name: string) {
    return this.link(name + ' (opens in a new tab)');
  }
  way(name: string) {
    return this.sheet.getByRole('link', { name });
  }
  sidewaysScroll() {
    return this.page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    );
  }
}
