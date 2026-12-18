import { expect, type Locator } from '@playwright/test';
import { setView, type Appearance } from '../fixtures/reflow';
import { Screen } from './screen';

const adminSite = 'http://127.0.0.1:' + (process.env['ADMIN_PORT'] ?? 4783);

export class AdminPage extends Screen {
  readonly confirmation = this.page.getByRole('alertdialog');
  /** The bar beside the page from MD. */
  readonly sidebar = this.page.locator('og-admin-root aside');
  readonly currentLink = this.sidebar.locator('nav a.active');

  /** Use one size and appearance for every page the test opens. Call before opening a page. */
  view(size: { width: number; height: number }, appearance: Appearance) {
    return setView(this.page, size, appearance);
  }

  async open(path: string) {
    await this.page.goto(adminSite + path);
  }

  async fit(width: number) {
    await this.page.setViewportSize({ width, height: 840 });
    await this.page.evaluate(() => document.fonts.ready);
    await expect
      .poll(() => this.page.evaluate(() => document.documentElement.scrollWidth))
      .toBe(width);
  }

  /** Where an element is, to a tenth of a pixel. */
  async box(element: Locator) {
    const { x, y, width, height } = (await element.boundingBox())!;
    const [left, top, wide, high] = [x, y, width, height].map((n) => Math.round(n * 10) / 10);
    return { x: left, y: top, width: wide, height: high };
  }

  /** A colour token of the design system, as the browser reports it. */
  token(name: string) {
    return this.page.evaluate((property) => {
      const probe = document.body.appendChild(document.createElement('i'));
      probe.style.color = `var(${property})`;
      const colour = getComputedStyle(probe).color;
      probe.remove();
      return colour;
    }, name);
  }

  escape() {
    return this.page.keyboard.press('Escape');
  }

  async checkAccessibility() {
    // A colour read halfway through a fade is neither the one before nor the one after.
    await this.page.evaluate(() =>
      Promise.allSettled(
        document
          .getAnimations()
          .filter((running) => running instanceof CSSTransition)
          .map((running) => running.finished),
      ),
    );
    expect(await this.accessibilityIssues()).toEqual([]);
  }

  reload() {
    return this.page.reload();
  }

  expectPath(path: string) {
    return expect(this.page).toHaveURL(adminSite + path);
  }

  /** Nothing is wider than the window. */
  async fits() {
    await expect
      .poll(() =>
        this.page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
      )
      .toBe(true);
  }
}
