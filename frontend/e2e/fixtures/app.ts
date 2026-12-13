import { test as base, expect } from '@playwright/test';
import { Home } from '../pages/home';
import type { Household } from '@oggio/api';
import { setup } from './setup';

export const test = base.extend<{ home: Home }>({
  home: async ({ page, baseURL }, use) => {
    const errors: string[] = [];
    page.on('pageerror', (e) => errors.push(e.message));
    page.on('console', (m) => {
      if (m.type() === 'error') errors.push(m.text());
    });
    await page.clock.setFixedTime(new Date('2026-07-11T12:00:00Z'));
    let steps = structuredClone(setup);
    let index = 0;
    const state = (): Household => ({
      next: steps[index]?.key ?? null,
      steps: steps.slice(0, index + 1),
    });
    await page.route('**/*', (route) => {
      const req = route.request(),
        url = new URL(req.url());
      if (url.origin === baseURL) {
        const call = req.method() + ' ' + url.pathname;
        if (call === 'DELETE /api/household') {
          steps = structuredClone(setup);
          index = 0;
          return route.fulfill({ status: 204 });
        }
        if (call === 'POST /api/household') return route.fulfill({ json: state() });
        if (call === 'PUT /api/steps/' + steps[index]?.key) {
          steps[index++].values = req.postDataJSON();
          return route.fulfill({ json: state() });
        }
        if (
          !url.pathname.startsWith('/api/') &&
          (req.resourceType() === 'document' || /\.(css|js|svg|ico|woff2)$/.test(url.pathname))
        )
          return route.continue();
      }
      errors.push(url.href);
      return route.abort();
    });
    await use(new Home(page));
    expect(errors).toEqual([]);
  },
});
