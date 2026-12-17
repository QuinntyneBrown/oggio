import { AdminPage } from './admin';

/** The Canadian film feed (L2-280). */
export class FilmFeedPage extends AdminPage {
  readonly connected = this.page.getByText(/••••1234/);
  readonly readToken = this.page.getByLabel('TMDB read access token');
  readonly state = this.page.getByTestId('feed-state');
  readonly sections = this.main.getByRole('heading', { level: 2 });
  readonly films = this.page.getByRole('list', { name: 'Next 30 days' }).getByRole('listitem');
  readonly poster = this.films.first().locator('img');
  readonly count = this.page.getByTestId('film-count');
  readonly credit = this.page.getByRole('img', { name: 'TMDB' });
  readonly feeding = this.page.getByRole('switch', { name: /Bring in new films/ });
  readonly showtimes = this.page.getByRole('switch', { name: /Link to showtimes/ });
  readonly settings = this.page.getByTestId('settings');
  readonly preview = this.page.getByRole('complementary', { name: 'Next 30 days' });

  async connect() {
    await this.readToken.fill('test-secret-1234');
    await this.choose('Connect');
  }
  choose(name: string) {
    return this.button(name).click();
  }
  certificate(name: string) {
    return this.radio(name).check();
  }
  days(name: RegExp) {
    return this.page.getByRole('radio', { name }).check();
  }
  pause() {
    return this.feeding.uncheck();
  }
}
