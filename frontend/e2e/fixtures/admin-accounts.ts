import { test as base } from './admin';
import { AdminAccountsPage } from '../pages/admin-accounts';

export const test = base.extend<{ accounts: AdminAccountsPage }>({
  accounts: async ({ page }, use) => use(new AdminAccountsPage(page)),
});
export { expect } from './admin';
