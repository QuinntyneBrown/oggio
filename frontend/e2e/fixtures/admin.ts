import { expect, test as base } from './admin-pages';
import { AdminServer } from './admin-api';

export const test = base.extend<{ api: AdminServer }>({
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
});
export { expect };
