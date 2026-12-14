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
    return this.page.getByLabel('What is it?');
  }
  async addPlan(name: string, place = '') {
    await this.go('Add');
    await this.activity.fill(name);
    if (place) await this.page.getByLabel('Where').fill(place);
    await this.go('Add plan');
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
  async chooseRadio(name: string) {
    await this.page.getByRole('radio', { name, exact: true }).check();
    await this.go();
  }
}
