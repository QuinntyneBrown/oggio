import { expect } from '@playwright/test';
import { setView, type Appearance } from '../fixtures/reflow';
import { Screen } from './screen';

export class AdminPage extends Screen {
  readonly confirmation = this.page.getByRole('alertdialog');

  /** Use one size and appearance for every page the test opens. Call before opening a page. */
  view(size: { width: number; height: number }, appearance: Appearance) {
    return setView(this.page, size, appearance);
  }

  async open(path: string) {
    await this.page.goto('http://127.0.0.1:4783' + path);
  }

  async fit(width: number) {
    await this.page.setViewportSize({ width, height: 840 });
    await this.page.evaluate(() => document.fonts.ready);
    await expect
      .poll(() => this.page.evaluate(() => document.documentElement.scrollWidth))
      .toBe(width);
  }

  escape() {
    return this.page.keyboard.press('Escape');
  }

  async checkAccessibility() {
    expect(await this.accessibilityIssues()).toEqual([]);
  }

  reload() {
    return this.page.reload();
  }

  expectPath(path: string) {
    return expect(this.page).toHaveURL('http://127.0.0.1:4783' + path);
  }
}
