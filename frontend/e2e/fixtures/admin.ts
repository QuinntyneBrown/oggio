import { expect, test as base } from '@playwright/test';
import { Screen } from '../pages/screen';
import { AdminServer } from './admin-api';

class AdminScreen extends Screen {
  readonly api = new AdminServer();
  readonly confirmation = this.page.getByRole('alertdialog');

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

  async checkAccessibility() {
    expect(await this.accessibilityIssues()).toEqual([]);
  }

  async failNext(endpoint: string, status = 503, detail = '') {
    await this.page.route(
      '**/api/admin/' + endpoint,
      (route) => route.fulfill({ status, json: { detail } }),
      { times: 1 },
    );
  }

  async hold(endpoint: string) {
    let release!: () => void;
    const wait = new Promise<void>((done) => {
      release = done;
    });
    await this.page.route(
      '**/api/admin/' + endpoint,
      async (route) => {
        await wait;
        await route.fallback();
      },
      { times: 1 },
    );
    return release;
  }
}

export const test = base.extend<{ admin: AdminScreen }>({
  admin: async ({ page }, use) => {
    const admin = new AdminScreen(page);
    page.on('pageerror', (error) => admin.api.errors.push(error.message));
    await page.route('**/api/**', (route) => admin.api.route(route));
    await use(admin);
    expect(admin.api.errors).toEqual([]);
  },
});
export { expect };
