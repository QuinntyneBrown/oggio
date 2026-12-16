import { expect } from '@playwright/test';
import { mockApi, type MockOptions } from './mock-api';
import { test as pages } from './pages';

/**
 * The Page Objects over the mocked API. Asking for any of them starts the mock, and the
 * test fails if the page made an unexpected request or logged an error. Tests that route
 * the API themselves set `mocked: false`.
 */
export const test = pages.extend<MockOptions & { mocked: boolean; api: void }>({
  complete: false,
  empty: false,
  mocked: true,
  api: async ({ page, baseURL, mocked, complete, empty }, use) => {
    if (!mocked) return use();
    const errors = await mockApi(page, baseURL!, { complete, empty });
    await use();
    expect(errors).toEqual([]);
  },
  welcome: async ({ api, welcome }, use) => {
    void api;
    await use(welcome);
  },
  setup: async ({ api, setup }, use) => {
    void api;
    await use(setup);
  },
  today: async ({ api, today }, use) => {
    void api;
    await use(today);
  },
  ahead: async ({ api, ahead }, use) => {
    void api;
    await use(ahead);
  },
  plans: async ({ api, plans }, use) => {
    void api;
    await use(plans);
  },
  household: async ({ api, household }, use) => {
    void api;
    await use(household);
  },
  unavailable: async ({ api, unavailable }, use) => {
    void api;
    await use(unavailable);
  },
  account: async ({ api, account }, use) => {
    void api;
    await use(account);
  },
});

export { expect } from '@playwright/test';
