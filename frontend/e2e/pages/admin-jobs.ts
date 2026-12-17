import { expect } from '@playwright/test';
import { AdminPage } from './admin';
export class JobsPage extends AdminPage {
  readonly progress = this.page.getByRole('status');
  readonly results = this.page.getByRole('article');
  readonly problem = this.page.getByRole('alert');
  readonly review = this.page.getByRole('dialog');
  readonly invalid = this.page.getByText(/No valid suggestion/);
  readonly nameField = this.page.getByLabel('Source name');
  readonly zone = this.page.getByLabel('Time zone');
  readonly matches = this.results.getByRole('link', { name: 'Matching events' });
  readonly cinemaPoster = this.page.locator('og-film-summary img');
  readonly cinemaCredit = this.page.getByRole('img', { name: 'TMDB' });
  readonly connected = this.page.getByText(/••••1234/);
  readonly readToken = this.page.getByLabel('TMDB read access token');
  openFilms() {
    return this.page.getByRole('link', { name: /Films from TMDB/ }).click();
  }
  async connectFilms() {
    await this.readToken.fill('test-secret-1234');
    await this.button('Connect').click();
  }
  limitFilms() {
    return this.radio('PG').check();
  }
  saveFilms() {
    return this.button('Save changes').click();
  }
  refreshFilms() {
    return this.button('Run now').click();
  }
  retryFilms() {
    return this.button('Try again').click();
  }
  async completeMapping() {
    await this.zone.fill('America/Toronto');
    await this.nameField.fill('Pool');
    await this.page.getByLabel('Region', { exact: true }).fill('Toronto');
    await this.page.getByLabel('Attribution', { exact: true }).fill('City Pool');
    await this.page.getByLabel('Terms URL').fill('https://pool.example/terms');
    await this.button('Revalidate').click();
    await this.button('Approve').click();
  }
  async approveAndRun() {
    await this.page.getByLabel('I confirm publisher permission').check();
    await this.button('Save and run this source').click();
  }
  async retryFailed(source: string) {
    await this.button('Retry failed (1)').click();
    await expect(this.review).toContainText(source);
    const confirm = this.review.getByRole('button', { name: 'Confirm run' });
    await expect(confirm).toBeEnabled();
    await confirm.press('Enter');
  }
  async selectAcrossPages() {
    await this.page.getByLabel('Select City Library 0 calendar0').press('Space');
    await this.page.getByRole('button', { name: 'Next', exact: true }).click();
    await this.page.getByLabel('Select City Library 20 calendar20').check();
    await this.openQuery();
  }
  async openQuery() {
    await this.button('Query').click();
  }
  async query(q: string) {
    await this.page.getByRole('textbox', { name: 'Query' }).fill(q);
    await this.button('Apply').press('Enter');
  }
  async reviewSelected() {
    await this.button('Run selected (2)').click();
  }
  async saveAndReopen() {
    await this.page.getByRole('button', { name: 'Saved searches' }).click();
    await this.page.getByLabel('Search name').fill('Failed calendars');
    await this.page.getByRole('button', { name: 'Save search', exact: true }).click();
    await this.page.reload();
    await this.page.getByRole('button', { name: 'Saved searches' }).click();
    await this.page.getByRole('button', { name: 'Use Failed calendars' }).click();
  }
  async readCalendar() {
    await this.page
      .getByRole('textbox', { name: 'Calendar address' })
      .fill('https://pool.example/events.ics');
    for (const name of ['Read calendar', 'Preview events', 'Review mappings'])
      await this.page.getByRole('button', { name, exact: true }).click();
  }
  async suggest() {
    await this.page.getByLabel('Allow local model').check();
    await this.button('Suggest settings').click();
  }
  async acceptSuggestion() {
    await this.button('Use suggested fields').click();
  }
  async reviewSource() {
    await this.nameField.fill('Pool');
    await this.button('Approve').click();
  }
  async backToMapping() {
    await this.button('Back').click();
  }
}
