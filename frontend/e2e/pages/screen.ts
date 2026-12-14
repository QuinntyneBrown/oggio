import AxeBuilder from '@axe-core/playwright';
import type { Page } from '@playwright/test';

/** Lists axe violations by rule, with the failing targets, so a failure names what to fix. */
export async function accessibilityIssues(page: Page) {
  const results = await new AxeBuilder({ page }).analyze();
  return results.violations.map((rule) => [
    rule.id,
    rule.nodes.map((node) => [node.target, node.failureSummary]),
  ]);
}

/**
 * Locators every screen shares. Each Page Object adds the locators and actions of its own
 * screen, so a spec reads which screen it is on from the object it uses.
 */
export abstract class Screen {
  constructor(readonly page: Page) {}

  heading(name: string) {
    return this.page.getByRole('heading', { name, exact: true });
  }
  link(name: string) {
    return this.page.getByRole('link', { name, exact: true });
  }
  button(name: string) {
    return this.page.getByRole('button', { name, exact: true });
  }
  radio(name: string) {
    return this.page.getByRole('radio', { name, exact: true });
  }
  /** Text that matches exactly, such as a sentence of copy. */
  text(value: string) {
    return this.page.getByText(value, { exact: true });
  }
  get main() {
    return this.page.getByRole('main');
  }
  get alert() {
    return this.page.getByRole('alert');
  }
  get status() {
    return this.page.getByRole('status');
  }
  /** The heading each route moves focus to when it opens. */
  get title() {
    return this.page.getByRole('heading', { level: 1 });
  }
  accessibilityIssues() {
    return accessibilityIssues(this.page);
  }
}
