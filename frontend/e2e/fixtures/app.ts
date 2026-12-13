import { test as base, expect } from '@playwright/test';
import { Home } from '../pages/home';

export const test = base.extend<{ home: Home }>({
  home: async ({ page, baseURL }, use) => {
    const errors: string[] = [];
    page.on('pageerror', (e) => errors.push(e.message));
    page.on('console', (m) => {
      if (m.type() === 'error') errors.push(m.text());
    });
    await page.clock.setFixedTime(new Date('2026-07-11T12:00:00Z'));
    await page.route('**/*', (route) => {
      const url = new URL(route.request().url());
      if (
        url.origin === baseURL &&
        (route.request().resourceType() === 'document' ||
          /\.(css|js|svg|ico|woff2)$/.test(url.pathname)) &&
        !url.pathname.startsWith('/api/')
      )
        return route.continue();
      errors.push(url.href);
      return route.abort();
    });
    await use(new Home(page));
    expect(errors).toEqual([]);
  },
});
