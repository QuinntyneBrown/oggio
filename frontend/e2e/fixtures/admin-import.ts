import { test as base, expect } from './admin';
import { AdminImport } from '../pages/admin-import';

export const test = base.extend<{ imports: AdminImport }>({
  imports: async ({ page }, use) => use(new AdminImport(page)),
});
export { expect };
