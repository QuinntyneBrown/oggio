import { expect, type Page } from '@playwright/test';
import type { ExplorePage } from '../pages/explore';

/** The time every area was read, in its own zone. Tests set the browser's clock to it. */
export const asOf = '2026-12-16T15:00:00-05:00';

type Time = [start: string, end: string | null, id?: string, score?: number];
export interface StoredEvent {
  title: string;
  venue: string;
  url: string;
  price?: number;
  category?: string;
  interests: string[];
  audience?: string;
  provider?: string;
  minAge: number;
  maxAge: number;
  checkedAt: string;
  check?: string;
  times: Time[];
}

/** One stored event as GET /api/events sends it: what the source left out is missing, not null. */
export function stored(title: string, times: Time[], more: Partial<StoredEvent> = {}): StoredEvent {
  return {
    title,
    venue: 'Community hall',
    url: 'https://example.org/' + encodeURIComponent(title),
    interests: [],
    audience: 'All ages',
    minAge: 0,
    maxAge: 120,
    checkedAt: '2026-12-16T06:10:00-05:00',
    times,
    ...more,
  };
}

/** More than 30 days ahead and checked by an import, so neither old limit may hide it. */
export const raptors = stored(
  'Raptors: Fierce & Feathered Dinosaurs',
  [
    ['2026-12-19T10:00:00-05:00', '2026-12-19T17:30:00-05:00'],
    ['2027-02-16T10:00:00-05:00', '2027-02-16T17:30:00-05:00'],
  ],
  { venue: 'Royal Ontario Museum', audience: 'Ages 5+', minAge: 5, interests: ['Science'] },
);
export const toronto = [
  stored(
    'Leisure swim',
    [
      ['2026-12-16T14:30:00-05:00', '2026-12-16T15:30:00-05:00'],
      ['2026-12-17T16:00:00-05:00', '2026-12-17T17:00:00-05:00'],
    ],
    { venue: 'Wellesley pool', price: 0, category: 'Swimming', provider: 'Toronto recreation' },
  ),
  raptors,
  stored('Winter festival concert', [['2027-01-23T19:00:00-05:00', null, 'A1B2C3D4E5F60718', 88]], {
    venue: 'Massey Hall',
    price: 25,
    checkedAt: '2026-12-02T06:10:00-05:00',
  }),
  stored('March Break pottery', [['2027-03-16T13:00:00-04:00', '2027-03-16T15:00:00-04:00']], {
    venue: 'Clay studio',
    audience: 'Ages 6–12',
    minAge: 6,
    maxAge: 12,
  }),
  stored('Holiday choir', [['2026-12-20T00:00:00-05:00', null]], { venue: 'Roy Thomson Hall' }),
];
export const hamilton = [
  stored('Block building', [['2026-12-18T10:00:00-05:00', '2026-12-18T11:00:00-05:00']], {
    venue: 'Central branch',
    provider: 'Hamilton Public Library',
  }),
];
const names = {
  'greater-toronto': 'Greater Toronto',
  'hamilton-burlington': 'Hamilton & Burlington',
};
export type AreaKey = keyof typeof names;

export function areaFile(key: AreaKey, events: StoredEvent[], at = asOf) {
  const count = events.reduce((sum, event) => sum + event.times.length, 0);
  return { key, name: names[key], timeZone: 'America/Toronto', asOf: at, count, events };
}

/** Serve these areas and record every address asked for. */
export async function serveEvents(
  page: Page,
  files: Partial<Record<AreaKey, StoredEvent[]>> = {
    'greater-toronto': toronto,
    'hamilton-burlington': hamilton,
  },
) {
  const asked: string[] = [];
  const areas = Object.entries(files).map(([key, events]) => areaFile(key as AreaKey, events));
  await page.route('**/api/events/areas', (route) => {
    asked.push('areas');
    return route.fulfill({ json: areas.map(({ key, name, count }) => ({ key, name, count })) });
  });
  await page.route('**/api/events?*', (route) => {
    const key = new URL(route.request().url()).searchParams.get('area');
    asked.push(key ?? 'no area');
    const file = areas.find((area) => area.key === key);
    return file ? route.fulfill({ json: file }) : route.fulfill({ status: 404 });
  });
  return asked;
}

/** Explore with Greater Toronto's events found and every filter on show. */
export async function openResults(explore: ExplorePage) {
  const { search } = explore;
  await serveEvents(explore.page);
  await explore.open();
  await explore.findIn('Greater Toronto');
  await expect(search.outcome).toHaveText('7 events');
  if ((await search.filters.getAttribute('aria-expanded')) === 'false')
    await search.filters.click();
}
