import { test as base } from './admin';
import { AdminImagesPage } from '../pages/admin-images';

export const test = base.extend<{ images: AdminImagesPage }>({
  images: async ({ page }, use) => use(new AdminImagesPage(page)),
});
export { expect } from './admin';
