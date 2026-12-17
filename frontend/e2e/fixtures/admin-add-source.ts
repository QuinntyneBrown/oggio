import { expect, test as base } from './admin';
import { AddSourcePage } from '../pages/admin-add-source';

const event = (title: string, day: number, more: object = {}) => ({
  title,
  venue: 'Salt Bay Lido',
  start: `2026-06-${day}T17:00:00Z`,
  end: `2026-06-${day}T19:00:00Z`,
  price: 4.5,
  minAge: 0,
  maxAge: 16,
  url: 'https://lido.example/' + day,
  ...more,
});
export const preview = {
  format: 'ical',
  accepted: 24,
  rejected: 2,
  duplicates: 1,
  links: [],
  venues: ['Salt Bay Lido', 'Sun Terrace'],
  blocker: null as string | null,
  localTimes: true,
  samples: [
    event('Family Splash Session', 14),
    event('Toddler Paddle', 16, { maxAge: 4, price: 0 }),
    event('Lido Lates', 20, { maxAge: 120, price: null, venue: 'Sun Terrace' }),
    event('Junior Lifeguard Taster', 21, { minAge: 9, maxAge: 14 }),
    event('Heritage Tour', 22, { maxAge: 120 }),
    event('Family Splash Session', 28),
  ],
};
const mapping = {
  url: 'https://lido.example/events.ics',
  name: 'Salt Bay Lido',
  region: 'Toronto',
  format: 'ical',
  zone: 'America/Toronto',
  venue: '',
  latitude: null,
  longitude: null,
  terms: 'https://lido.example/terms',
  credit: 'Salt Bay Lido Trust',
  usage: 'Hosted event listings',
};
const revision = (version: number, action: string) => ({
  id: 'lido',
  version,
  mapping,
  action,
  enabled: true,
  approved: true,
  changedAt: `2026-06-1${version}T12:00:00Z`,
  actor: 'priya',
});

export const test = base.extend<{
  wizard: AddSourcePage;
  /** What the publisher sends for each address, and what was saved. */
  publisher: { replies: Record<string, object>; read: string[]; saved: string[] };
}>({
  publisher: async ({}, use) => use({ replies: {}, read: [], saved: [] }),
  wizard: async ({ page, publisher }, use) => {
    await page.route('**/api/admin/jobs/preview', (route) => {
      const { url } = route.request().postDataJSON().mapping;
      publisher.read.push(url);
      const reply = publisher.replies[url] ?? {};
      return 'duplicate' in reply
        ? route.fulfill({ status: 409, json: reply })
        : route.fulfill({ json: { ...preview, ...reply } });
    });
    await page.route('**/api/admin/jobs/attempts', (route) => route.fulfill({ json: [] }));
    await page.route('**/api/admin/jobs/sources/lido', (route) =>
      route.fulfill({ json: [revision(3, 'approve'), revision(2, 'draft')] }),
    );
    await page.route('**/api/admin/jobs/sources', (route) => {
      const { action, permission, version, mapping } = route.request().postDataJSON();
      publisher.saved.push(`${action} ${mapping.name} ${permission}`);
      const approved = action === 'approve';
      return route.fulfill({
        json: {
          ...revision(version + 1, action),
          mapping,
          enabled: approved,
          approved,
        },
      });
    });
    await use(new AddSourcePage(page));
  },
});
export { expect };
