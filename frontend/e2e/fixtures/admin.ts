import { expect, test as base } from '@playwright/test';
import { AdminPage } from '../pages/admin';
import { AdminServer } from './admin-api';

export const test = base.extend<{ api: AdminServer; admin: AdminPage }>({
  api: [
    async ({ page }, use) => {
      const api = new AdminServer(page);
      page.on('pageerror', (error) => api.errors.push(error.message));
      await page.route('**/api/**', (route) => api.route(route));
      await use(api);
      expect(api.errors).toEqual([]);
    },
    { auto: true },
  ],
  admin: async ({ page }, use) => use(new AdminPage(page)),
});
export { expect };
