import { test as base, expect } from '@playwright/test';
import { AdminSignInPage } from '../pages/admin-sign-in';
import { AdminShell } from '../pages/admin-shell';

export const test = base.extend<{ signIn: AdminSignInPage; shell: AdminShell }>({
  signIn: async ({ page }, use) => use(new AdminSignInPage(page)),
  shell: async ({ page }, use) => use(new AdminShell(page)),
});

export { expect };
