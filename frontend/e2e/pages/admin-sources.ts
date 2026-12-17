import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';
import { QueryField } from './query-field';

/** The Sources page: its summary, chart and list of what needs attention (L2-353). */
export class SourcesPage extends AdminPage {
  readonly summary = this.page.getByTestId('summary');
  readonly dot = this.summary.locator('.dot');
  readonly chart = this.page.getByRole('region', { name: 'Reading over time' });
  readonly picture = this.chart.getByRole('img');
  readonly bars = this.picture.locator('.bar');
  readonly segments = this.bars.last().locator('i');
  readonly legend = this.chart.getByRole('list').getByRole('listitem');
  readonly keys = this.legend.locator('i');
  readonly byType = this.chart.getByRole('checkbox', { name: 'By type' });
  readonly measure = this.chart.getByRole('combobox', { name: 'Measure' });
  readonly days = this.chart.getByRole('rowheader');
  readonly firstDay = this.chart.getByRole('row').nth(1).getByRole('cell');
  readonly attention = this.page.getByRole('region', { name: 'Needs attention' });
  readonly problems = this.attention.getByRole('listitem');
  readonly problemNames = this.problems.getByRole('link').filter({ hasNotText: 'Review' });
  readonly review = this.page.getByRole('dialog');
  readonly results = this.page.getByRole('article');

  readonly list = this.page.getByRole('region', { name: 'All sources' });
  readonly filters = this.list.getByRole('group', { name: 'Status' }).getByRole('button');
  readonly query = this.page.getByRole('textbox', { name: 'Query' });
  readonly field = new QueryField(this.main, this.query);
  readonly mistake = this.list.getByRole('alert');
  readonly films = this.list.getByRole('link', { name: 'Films from TMDB' });
  readonly selection = this.page.getByRole('region', { name: 'Selected sources' });
  readonly saved = this.page.getByRole('region', { name: 'Saved queries' });

  readonly panel = this.page.locator('.dialog--drawer .dialog__panel');
  readonly notice = this.panel.getByTestId('notice');
  readonly facts = this.panel.locator('dl').first();
  readonly past = this.panel.getByRole('region', { name: 'Recent runs' });
  readonly pastRuns = this.past.getByRole('listitem');
  readonly footer = this.panel.locator('footer');
  readonly question = this.page.getByRole('dialog', { name: /^Run .* now\?$/ });

  drawerHeading(name: string) {
    return this.panel.getByRole('heading', { name });
  }
  pastRunLink(index: number) {
    return this.pastRuns.nth(index).getByRole('link');
  }
  /** Waits for the drawer to stop sliding. */
  async settle() {
    await this.panel.evaluate((e) => Promise.all(e.getAnimations().map((a) => a.finished)));
  }
  openSource(name: string) {
    return this.name(name).click();
  }
  inDrawer(name: string) {
    return this.panel.getByRole('button', { name, exact: true });
  }
  drawerLink(name: string | RegExp) {
    return this.panel.getByRole('link', { name });
  }
  closeDrawer() {
    return this.inDrawer('Close').click();
  }
  choose(name: string) {
    return this.inDrawer(name).click();
  }
  scrolled() {
    return this.page.evaluate(() => window.scrollY);
  }
  /** The row of one source. */
  row(name: string) {
    return this.results.filter({ hasText: name });
  }
  name(source: string) {
    return this.row(source).getByRole('link', { name: source, exact: true });
  }
  cell(name: string, part: string) {
    return this.row(name).locator('.' + part);
  }
  heads() {
    return this.list.locator('.heads > span').filter({ visible: true });
  }
  pick(name: string) {
    return this.row(name).getByRole('checkbox').check();
  }
  pickAll() {
    return this.list.getByRole('checkbox', { name: 'Select all' }).check();
  }
  clearQuery() {
    return this.button('Clear query').click();
  }
  retrySelected(count: number) {
    return this.button(`Retry failed (${count})`).click();
  }
  runSelected() {
    return this.button('Run selected').click();
  }
  clearSelection() {
    return this.button('Clear').click();
  }
  filter(name: string) {
    return this.filters.filter({ hasText: name }).click();
  }
  run(name: string) {
    return this.row(name).getByRole('button', { name: /^(Run|Retry)/ });
  }
  async ask(query: string) {
    await this.query.fill(query);
    await this.query.press('Enter');
  }
  async save(name: string) {
    await this.button('Save query').click();
    await this.page.getByLabel('Name', { exact: true }).fill(name);
    await this.page.getByRole('dialog').getByRole('button', { name: 'Save', exact: true }).click();
  }
  async useSaved(name: string) {
    await this.button('Saved queries').click();
    await this.saved.getByRole('button', { name: 'Use ' + name }).click();
  }
  action(name: string) {
    return this.page.getByRole('main').getByText(name, { exact: true });
  }
  range(days: 7 | 14) {
    return this.chart.getByRole('button', { name: `${days} days` });
  }
  /** The fill of each mark. */
  colours(marks: Locator) {
    return marks.evaluateAll((all) => all.map((mark) => getComputedStyle(mark).backgroundColor));
  }
  show(days: 7 | 14) {
    return this.range(days).click();
  }
  askToRetry(name: string) {
    return this.retry(name).click();
  }
  seeAll(count: number) {
    return this.button(`See all ${count}`).click();
  }
  loadAgain() {
    return this.button('Try again').click();
  }
  showNumbers() {
    return this.chart.getByText('Every day’s numbers').click();
  }
  problem(name: string) {
    return this.problems.filter({ hasText: name });
  }
  retry(name: string) {
    return this.problem(name).getByRole('button', { name: 'Retry' });
  }
  reviewLink(name: string) {
    return this.problem(name).getByRole('link', { name: 'Review' });
  }
}
