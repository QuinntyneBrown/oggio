import { test as base, expect } from './admin-jobs';
export const test = base.extend<{ films: { runs: number; fail: boolean; ceiling: string } }>({
  films: async ({ page }, use) => {
    let suffix = '';
    let settings = { enabled: true, window: 'release-day', search: true, ceiling: '14A' };
    const state = {
      runs: 0,
      fail: false,
      get ceiling() {
        return settings.ceiling;
      },
    };
    await page.route('**/api/admin/films**', (route) => {
      const req = route.request();
      if (req.method() !== 'GET') expect(req.headers()['x-oggio-admin']).toBe('1');
      if (req.method() === 'PUT') settings = req.postDataJSON();
      if (state.fail) return route.fulfill({ status: 502 });
      if (req.url().endsWith('/run')) state.runs++;
      else if (req.method() === 'POST') suffix = req.postDataJSON().token.slice(-4);
      return route.fulfill({
        json: {
          suffix,
          checkedAt: suffix ? '2026-12-18T03:00:00Z' : null,
          settings,
          films: suffix
            ? [
                {
                  id: 4,
                  title: 'Fox',
                  certificate: '14A',
                  release: '2026-12-18',
                  runtime: 94,
                  poster: '/images/charlie-brown-christmas.jpg',
                },
              ]
            : [],
        },
      });
    });
    await use(state);
  },
});
export { expect };
