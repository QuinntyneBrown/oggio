import { expect, test as base } from '@playwright/test';
import { AdminPage } from '../pages/admin';
import { AdminSignInPage } from '../pages/admin-sign-in';
import { AdminShell } from '../pages/admin-shell';
import { AdminServer } from './admin-api';

export const test = base.extend<{
  api: AdminServer;
  admin: AdminPage;
  shell: AdminShell;
  signIn: AdminSignInPage;
}>({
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
  signIn: async ({ page }, use) => use(new AdminSignInPage(page)),
  shell: async ({ page }, use) => use(new AdminShell(page)),
  admin: async ({ page }, use) => use(new AdminPage(page)),
});
export { expect };
