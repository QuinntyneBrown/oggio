import { AdminPage } from './admin';

/** Adding a source, or editing one, step by step (L2-356). */
export class AddSourcePage extends AdminPage {
  readonly name = this.page.getByRole('heading', { level: 1 });
  readonly question = this.page.getByRole('heading', { level: 2 });
  readonly said = this.main.getByRole('status').first();
  readonly steps = this.page.getByRole('list', { name: 'Steps' });
  readonly current = this.steps.locator('[aria-current="step"]');
  readonly header = this.page.locator('og-source-wizard > header');
  readonly bar = this.page.locator('og-source-wizard > footer');
  readonly navigation = this.page.getByRole('navigation', { name: 'Admin' });
  readonly address = this.page.getByRole('textbox', { name: 'Source address' });
  readonly films = this.page.getByRole('link', { name: /Films from TMDB/ });
  readonly found = this.page.getByTestId('found');
  readonly problem = this.page.getByRole('alert');
  readonly cards = this.page.getByRole('list', { name: 'Events' }).locator('> li');
  readonly leftOut = this.page.getByTestId('left-out');
  readonly rows = this.page.getByRole('list', { name: 'Settings' }).locator('> li');
  readonly sample = this.page.getByLabel('Test with');
  readonly checks = this.page.getByRole('list', { name: 'Checked' }).locator('> li');
  readonly permission = this.page.getByLabel('I confirm publisher permission');
  readonly versions = this.page.getByTestId('version');

  async read(address: string) {
    await this.address.fill(address);
    await this.choose('Read events');
  }
  step(name: string) {
    return this.steps.getByRole('button', { name });
  }
  goTo(name: string) {
    return this.step(name).click();
  }
  choose(name: string) {
    return this.button(name).click();
  }
  row(name: string) {
    return this.rows.filter({ has: this.page.getByText(name, { exact: true }) });
  }
  field(name: string) {
    return this.page.getByLabel(name, { exact: true });
  }
  async set(values: Record<string, string>) {
    for (const [name, value] of Object.entries(values)) await this.field(name).fill(value);
  }
  allow() {
    return this.permission.check();
  }
  openHistory() {
    return this.page.getByText('History', { exact: true }).click();
  }
  closePage() {
    return this.link('Close').click();
  }
  /** How many cards share the first line. */
  async columns() {
    const tops = await this.cards.evaluateAll((all) =>
      all.map((e) => Math.round(e.getBoundingClientRect().top)),
    );
    return tops.filter((top) => top === tops[0]).length;
  }
}
