import { AdminPage } from './admin';

/** Event image manager, including deep links from the catalogue and Home page. */
export class AdminImagesPage extends AdminPage {
  readonly eventsTab = this.page
    .getByRole('navigation', { name: 'Admin' })
    .getByRole('link', { name: 'Events' });
  readonly back = this.main.getByRole('link', { name: 'Events', exact: true });
  readonly retry = this.button('Try again');
  readonly banner = this.text('On the home page');
  readonly draft = this.text('Draft');
  readonly empty = this.heading('No images yet');
  readonly photos = this.main.locator('button[aria-pressed]');
  readonly addMore = this.button('Add more');

  visit(eventId: string) {
    return this.open('/events/' + encodeURIComponent(eventId) + '/images');
  }

  photo(name: string) {
    return this.main.getByRole('button', { name });
  }

  goBack() {
    return this.back.click();
  }

  returnFromMissingEvent() {
    return this.link('Back to events').click();
  }

  retryLoading() {
    return this.retry.click();
  }
}
