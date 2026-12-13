import AxeBuilder from '@axe-core/playwright';
import type { Page } from '@playwright/test';
export class Home {
  constructor(readonly page: Page) {}
  heading(name: string) {
    return this.page.getByRole('heading', { name, exact: true });
  }
  link(name: string) {
    return this.page.getByRole('link', { name, exact: true });
  }
  plan(name: string) {
    return this.page.getByText(name, { exact: true });
  }
  get activity() {
    return this.page.getByLabel('Activity');
  }
  async addPlan(name: string) {
    await this.page.getByLabel('Activity').fill(name);
    await this.page.getByRole('combobox', { name: 'Day', exact: true }).selectOption('Saturday');
    await this.page.getByLabel('Start').fill('15:00');
    await this.page.getByLabel('End').fill('16:00');
    await this.go('Add commitment');
  }
  get days() {
    return this.page.getByRole('listitem');
  }
  async accessibilityIssues() {
    const results = await new AxeBuilder({ page: this.page }).analyze();
    return results.violations.map((rule) => [
      rule.id,
      rule.nodes.map((node) => [node.target, node.failureSummary]),
    ]);
  }
  open() {
    return this.page.goto('/');
  }
  get brand() {
    return this.page.getByRole('img', { name: 'Oggio', exact: true });
  }
  get answer() {
    return this.page.getByRole('textbox');
  }
  button(name: string) {
    return this.page.getByRole('button', { name, exact: true });
  }
  go(name = 'Continue') {
    return this.button(name).click();
  }
  async enter(value: string) {
    await this.answer.fill(value);
    await this.go();
  }
  async choose(name: string) {
    await this.go(name);
    await this.go();
  }
}
