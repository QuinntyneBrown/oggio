import { test as base, expect } from './admin';
import { JobsPage } from '../pages/admin-jobs';
const now = '2026-06-13T08:00:00Z';
const sources = Array.from({ length: 60 }, (_, i) => ({
  id: 'calendar' + i,
  host: 'library.example',
  name: 'City Library ' + i,
  region: 'Toronto',
  format: 'ical',
  enabled: true,
  approved: true,
  status: i === 0 ? 'Failed' : 'Healthy',
  upcoming: 0,
}));
const runs = Array.from({ length: 360 }, (_, i) => ({
  job: 'Discovery',
  id: 'run' + i,
  status: 'Partial',
  queuedAt: new Date(Date.parse(now) - i * 21600000).toISOString(),
  checked: 500,
  added: 0,
  upcoming: 12,
}));
const dashboard = {
  environment: 'Test',
  now,
  sources,
  runs,
  unavailable: [],
  schedule: '0 10,12,16,21 * * *',
};

export const test = base.extend<{
  jobs: JobsPage;
  retry: { starts: number; done: boolean };
  suggestion: string;
  calendar: { starts: number; approvedZone: string };
}>({
  jobs: async ({ page }, use) => {
    await page.route('**/api/admin/jobs', (route) => route.fulfill({ json: dashboard }));
    await use(new JobsPage(page));
  },
  retry: async ({ page }, use) => {
    const state = { starts: 0, done: false };
    const original = {
      job: 'Discovery',
      id: 'original',
      status: 'Partial',
      selected: ['calendar0', 'calendar1'],
      queuedAt: now,
      results: [
        { source: 'calendar0', status: 'Failed', reason: 'Publisher unavailable' },
        { source: 'calendar1', status: 'Completed' },
      ],
    };
    await page.route('**/api/admin/jobs**', async (route) => {
      const request = route.request(),
        path = new URL(request.url()).pathname;
      if (request.method() === 'POST') {
        expect(request.postDataJSON().sources).toEqual(['calendar0']);
        state.starts++;
        return route.fulfill({ json: { id: 'retry' } });
      }
      const retry = {
        ...original,
        id: 'retry',
        status: state.done ? 'Completed' : 'Running',
        selected: ['calendar0'],
        results: state.done ? [{ source: 'calendar0', status: 'Completed' }] : [],
      };
      return route.fulfill({
        json: path.endsWith('/original')
          ? original
          : path.endsWith('/retry')
            ? retry
            : { ...dashboard, runs: state.starts ? [retry, original] : [original] },
      });
    });

    await use(state);
  },
  suggestion: ['{"enable":true}', { option: true }],
  calendar: async ({ page, suggestion }, use) => {
    const state = { starts: 0, approvedZone: '' };
    await page.addInitScript(
      (reply) =>
        Object.defineProperty(window, 'LanguageModel', {
          value: {
            availability: async () => 'available',
            create: async () => ({ destroy() {}, prompt: async () => reply }),
          },
        }),
      suggestion,
    );
    await page.route('**/api/admin/jobs/sources', (route) => {
      const body = route.request().postDataJSON();
      expect(body).toMatchObject({ action: 'approve', permission: true });
      state.approvedZone = body.mapping.zone;
      return route.fulfill({
        json: { ...body, id: 'pool', version: 1, enabled: true, approved: true },
      });
    });
    await page.route('**/api/admin/jobs/runs', (route) => {
      expect(route.request().postDataJSON()).toMatchObject({ all: false, sources: ['pool'] });
      state.starts++;
      return route.fulfill({ json: { id: 'poolcheck' } });
    });
    await page.route('**/api/admin/jobs/runs/poolcheck', (route) =>
      route.fulfill({
        json: {
          id: 'poolcheck',
          job: 'Discovery',
          selected: ['pool'],
          status: 'Completed',
          results: [{ source: 'pool', status: 'Completed', checked: 1, added: 1 }],
        },
      }),
    );
    await page.route('**/api/admin/jobs/preview', (route) =>
      route.fulfill({
        json: {
          format: 'ical',
          accepted: 1,
          rejected: 0,
          duplicates: 0,
          links: [],
          venues: [],
          samples: [
            {
              title: '<script>throw Error()</script>',
              venue: 'Pool',
              start: now,
              end: now,
              price: null,
              minAge: 0,
              maxAge: 120,
              url: 'https://pool.example/',
            },
          ],
        },
      }),
    );

    await use(state);
  },
});
export { expect };
