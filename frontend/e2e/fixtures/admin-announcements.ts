import { test as base } from './admin-images';
import { recordAnnouncements } from './announcements';

/** Admin tests that listen to every live region from the first page load. */
export const test = base.extend<{ listening: void }>({
  listening: [
    async ({ page }, use) => {
      await recordAnnouncements(page);
      await use();
    },
    { auto: true },
  ],
});
export { expect } from './admin-images';
