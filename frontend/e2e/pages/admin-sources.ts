import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';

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
  readonly review = this.page.getByRole('dialog', { name: 'Review discovery' });
  readonly results = this.page.getByRole('article');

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
