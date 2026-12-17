import { AdminPage } from './admin';

/** One run of the sources (L2-360). */
export class RunPage extends AdminPage {
  readonly how = this.page.getByTestId('how');
  readonly outcome = this.page.getByRole('region', { name: 'How it went' });
  readonly headline = this.outcome.getByRole('status');
  readonly dot = this.outcome.locator('.dot');
  readonly about = this.outcome.getByTestId('about');
  readonly bar = this.outcome.getByRole('progressbar');
  readonly figures = this.outcome.locator('dl > div');

  readonly list = this.page.getByRole('region', { name: 'Sources in this run' });
  readonly filters = this.list.getByRole('group', { name: 'Result' }).getByRole('button');
  readonly rows = this.list.getByRole('listitem');
  readonly names = this.rows.locator('.name a');
  readonly checked = this.rows.getByRole('link', { name: / checked$/ });
  readonly heads = this.list.getByText('Took', { exact: true });

  readonly details = this.page.getByRole('region', { name: 'Times and details' });
  readonly facts = this.details.locator('dl');
  readonly numbers = this.details.getByRole('table');
  readonly question = this.page.getByRole('dialog', { name: /^Run .* now\?$/ });
  readonly events = this.main.getByRole('link', { name: 'See its events' });
  readonly retry = this.main.getByRole('button', { name: /^Retry \d/ });
  readonly again = this.main.getByRole('button', { name: 'Try again' });
  readonly back = this.main.getByRole('link', { name: 'Sources', exact: true });

  filter(name: string) {
    return this.filters.filter({ hasText: name }).click();
  }
  ask() {
    return this.retry.click();
  }
  confirm() {
    return this.question.getByRole('button', { name: 'Run now' }).click();
  }
  showUtc() {
    return this.details.getByRole('button', { name: 'Show UTC' }).click();
  }
  openNumbers() {
    return this.details.getByText('Every source’s numbers').click();
  }
  tryAgain() {
    return this.again.click();
  }
}
