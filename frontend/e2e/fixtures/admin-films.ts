import { test as base, expect } from './admin-jobs';
import { FilmFeedPage } from '../pages/admin-film-feed';

const poster = '/images/charlie-brown-christmas.jpg';
const catalogue = [
  {
    id: 4,
    title: 'Fox',
    certificate: '14A',
    release: '2026-12-18',
    runtime: 94,
    genres: 'Drama',
    poster,
  },
  {
    id: 5,
    title: 'The Kite Makers',
    certificate: 'G',
    release: '2026-12-25',
    runtime: 88,
    genres: 'Animation, Family',
    poster: null,
  },
];
interface Publisher {
  runs: number;
  fail: boolean;
  /** The last refresh failed. */
  failed: boolean;
  suffix: string;
  settings: { enabled: boolean; window: string; search: boolean; ceiling: string };
  /** Staff's tags by film number (L2-392). */
  tags: Record<string, string[]>;
}
export const test = base.extend<{ films: Publisher; feed: FilmFeedPage }>({
  feed: async ({ page }, use) => use(new FilmFeedPage(page)),
  films: async ({ page }, use) => {
    const state: Publisher = {
      runs: 0,
      fail: false,
      failed: false,
      suffix: '',
      settings: { enabled: true, window: 'release-day', search: true, ceiling: '14A' },
      tags: {},
    };
    await page.route('**/api/admin/films**', (route) => {
      const req = route.request();
      if (req.method() !== 'GET') expect(req.headers()['x-oggio-admin']).toBe('1');
      if (state.fail) return route.fulfill({ status: 502 });
      if (req.method() === 'PUT') state.settings = req.postDataJSON();
      if (req.url().endsWith('/run')) state.runs++;
      else if (req.method() === 'POST') state.suffix = req.postDataJSON().token.slice(-4);
      const { suffix, failed, settings } = state;
      return route.fulfill({
        json: {
          suffix: suffix || null,
          failed,
          checkedAt: suffix ? new Date(Date.now() - 7 * 3_600_000).toISOString() : null,
          settings,
          films: suffix ? catalogue : [],
          tags: state.tags,
        },
      });
    });
    await use(state);
  },
});
export { expect };
