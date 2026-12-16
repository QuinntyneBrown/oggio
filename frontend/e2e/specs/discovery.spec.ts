// Acceptance Test
// Traces to: L2-040, L2-041, L2-042, L2-062, L2-073, L2-074, L2-086, L2-088, L2-112
// Description: Search only calendar facts on this device, with optional local model assistance.
import { expect, type Page } from '@playwright/test';
import type { DiscoveryEvent, DiscoveryWindow } from '@oggio/api';
import { test } from '../fixtures/app';
import { day } from '../fixtures/day';

test.use({ complete: true, timezoneId: 'Asia/Tokyo' });

const session: DiscoveryEvent = {
  title: 'Garden workshop',
  venue: 'Community centre',
  url: 'https://example.org/garden',
  start: '2026-07-11T14:00:00-04:00',
  end: '2026-07-11T15:15:00-04:00',
  minutes: 10,
  price: 0,
  category: 'Crafts',
  interests: [],
  provider: 'Toronto recreation',
  audience: 'All ages',
  minAge: 0,
  maxAge: 120,
  verifiedToday: true,
  confidence: 'Verified',
};
const evening = {
  ...session,
  title: 'Piano concert',
  start: '2026-07-12T18:00:00-04:00',
  end: null,
  price: null,
  verifiedToday: false,
  minutes: 20,
  confidence: 'Likely',
};
const listings: DiscoveryWindow = {
  asOf: '2026-07-11T08:00:00-04:00',
  days: 7,
  travel: 'walk',
  travelLimit: 25,
  timeZone: 'America/Toronto',
  checkedCount: 12,
  events: [
    session,
    evening,
    ...Array.from({ length: 8 }, (_, index) => ({ ...session, title: 'Craft club ' + index })),
  ],
};

/** The Find outings list: virtually scrolled, so only cards near the screen are in the page. */
const results = (page: Page) => page.getByRole('list', { name: 'Outing results' });
async function toBottom(page: Page) {
  await page.evaluate(() => window.scrollTo(0, document.documentElement.scrollHeight));
}

async function setup(page: Page) {
  const requested: string[] = [];
  await page.route('**/api/forecast?days=7', (r) =>
    r.fulfill({
      json: [
        { ...day, optionCount: 9 },
        { ...day, date: '2026-07-12', picks: [], optionCount: 1 },
      ],
    }),
  );
  await page.route('**/api/discovery**', (r) => {
    const url = new URL(r.request().url());
    requested.push(url.search);
    return r.fulfill({ json: { ...listings, days: Number(url.searchParams.get('days')) } });
  });
  await page.goto('/ahead');
  return requested;
}
for (const width of [320, 390, 768, 1280]) {
  test(
    'searches the week locally and preserves local event times at ' + width,
    async ({ ahead, page }) => {
      await page.setViewportSize({ width, height: 844 });
      await page.emulateMedia({ colorScheme: width === 1280 || width === 390 ? 'dark' : 'light' });
      const calls = await setup(page);
      await expect(ahead.button('Browse 10 outings')).toBeVisible();
      expect(calls).toEqual([]);
      const worker = page.waitForEvent('worker');
      await page.getByRole('button', { name: /View outing for Tomorrow/ }).click();
      await worker;
      await expect(ahead.heading('Find outings')).toBeFocused();
      await expect(ahead.heading(evening.title)).toBeVisible();
      await expect(page.getByRole('article')).toHaveCount(1);
      await expect(page.getByRole('article')).toContainText('6:00 pm · end unlisted');
      await expect(page.getByRole('article')).toContainText('Check price');
      if (width < 768) await ahead.button('Filters').click();
      await expect(page.getByRole('combobox', { name: 'Day' })).toHaveValue('2026-07-12');
      expect(await ahead.unlabelledFields()).toEqual([]);
      await ahead.button('Free only').click();
      await expect(page.getByRole('status')).toContainText('Nothing matches');
      await ahead.button('Clear filters').click();
      await expect(results(page).getByRole('listitem').first()).toHaveAttribute(
        'aria-setsize',
        '10',
      );
      await expect(page.getByRole('article').first()).toContainText('2:00 pm – 3:15 pm');
      await expect(page.getByRole('button', { name: /Show more/ })).toHaveCount(0);
      await toBottom(page);
      await expect(ahead.heading('Craft club 7')).toBeVisible();
      await expect(results(page).getByRole('listitem').last()).toHaveAttribute(
        'aria-posinset',
        '10',
      );
      const search = page.getByRole('searchbox');
      await search.fill('concert');
      await expect(page.getByRole('article')).toHaveCount(1);
      await page.getByRole('combobox', { name: 'Time' }).selectOption('morning');
      await expect(page.getByRole('status')).toContainText('Nothing matches');
      await page.getByRole('combobox', { name: 'Time' }).selectOption('evening');
      await expect(ahead.heading('Piano concert')).toBeVisible();
      expect(calls).toEqual(['?days=7']);
      expect(page.url()).toMatch(/\/ahead$/);
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      expect(await ahead.accessibilityIssues()).toEqual([]);
      await ahead.button('Back to forecast').click();
      await expect(ahead.button('Browse 10 outings')).toBeFocused();
      await ahead.month.click();
      await ahead.button('Find outings').click();
      await expect(results(page).getByRole('listitem').first()).toHaveAttribute(
        'aria-setsize',
        '10',
      );
      expect(calls).toEqual(['?days=7', '?days=30']);
    },
  );
}

test('falls back without a worker or installed model and never navigates to an unsafe URL', async ({
  ahead,
  page,
}) => {
  await page.addInitScript(() => {
    Object.defineProperty(window, 'Worker', { value: undefined });
    Object.defineProperty(window, 'LanguageModel', { value: undefined });
  });
  const requests = await setup(page);
  await ahead.button('Browse 10 outings').click();
  await page.getByRole('searchbox').fill('garden');
  await ahead.button('Ask on-device AI').click();
  await expect(page.getByRole('status')).toContainText('No compatible AI');
  await expect(ahead.heading(session.title)).toBeVisible();
  expect(requests).toEqual(['?days=7']);
  await ahead.button('Back to forecast').click();
  await page.route(
    '**/api/discovery**',
    (r) =>
      r.fulfill({ json: { ...listings, events: [{ ...session, url: 'javascript:alert(1)' }] } }),
    { times: 1 },
  );
  await ahead.button('Browse 10 outings').click();
  await expect(page.getByText('We couldn’t load nearby outings.')).toBeVisible();
  await expect(page.getByRole('article')).toHaveCount(0);
  await ahead.button('Try again').click();
  await expect(ahead.heading(session.title)).toBeVisible();
});

test('uses only actual matches from a structured model response and clears them on edit', async ({
  ahead,
  page,
}) => {
  await page.addInitScript(() => {
    Object.defineProperty(window, 'LanguageModelToolSuccess', { value: undefined });
    Object.defineProperty(window, 'LanguageModel', {
      value: {
        availability: async () => 'available',
        create: async () => ({
          prompt: async () => JSON.stringify({ topics: ['Music'], keywords: [], exclude: [] }),
          destroy() {},
        }),
      },
    });
  });
  const requests = await setup(page);
  await ahead.button('Browse 10 outings').click();
  const search = page.getByRole('searchbox');
  await search.fill('something melodic');
  await expect(page.getByRole('status')).toContainText('Nothing matches');
  await ahead.button('Ask on-device AI').click();
  await expect(ahead.heading(evening.title)).toBeVisible();
  await ahead.button('Use exact search').click();
  await expect(page.getByRole('status')).toContainText('Nothing matches');
  await ahead.button('Ask on-device AI').click();
  await expect(ahead.heading(evening.title)).toBeVisible();
  await search.fill('garden');
  await expect(ahead.heading(session.title)).toBeVisible();
  await expect(ahead.heading(evening.title)).toHaveCount(0);
  expect(requests).toEqual(['?days=7']);
});

test('removes an expired departure without collapsing the results or moving keyboard focus', async ({
  ahead,
  page,
}) => {
  const calls = await setup(page);
  const first = { ...session, title: 'Morning club', start: '2026-07-11T08:11:00-04:00' };
  await page.route('**/api/discovery?days=7', (r) =>
    r.fulfill({
      json: { ...listings, events: [first, ...listings.events.slice(1)] },
    }),
  );
  await ahead.button('Browse 10 outings').click();
  await expect(ahead.heading(first.title)).toBeVisible();
  await toBottom(page);
  const link = page.getByRole('article', { name: 'Craft club 6' }).getByRole('link').first();
  await link.focus();
  await page.clock.setFixedTime(new Date('2026-07-11T12:02:00Z'));
  await page.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
  await expect(ahead.heading(first.title)).toHaveCount(0);
  await expect(results(page).getByRole('listitem').first()).toHaveAttribute('aria-setsize', '9');
  await expect(link).toBeFocused();
  expect(calls).toEqual([]);
});

test('refreshes the household date after midnight without destroying active search text', async ({
  ahead,
  page,
}) => {
  let week = 0;
  let reads = 0;
  await page.route('**/api/forecast?days=7', (r) => {
    const date = week++ === 0 ? '2026-07-11' : '2026-07-12';
    return r.fulfill({
      json: [{ ...day, date, optionCount: 1, recheckAfterSeconds: week === 1 ? 5 : 3600 }],
    });
  });
  await page.route('**/api/discovery?days=7', (r) => {
    const asOf = reads++ === 0 ? '2026-07-11T23:59:56-04:00' : '2026-07-12T00:00:04-04:00';
    return r.fulfill({ json: { ...listings, asOf, events: [evening] } });
  });
  await page.goto('/ahead');
  await ahead.button('Browse 1 outing').click();
  await page.getByRole('searchbox').fill('tomorrow');
  await expect(ahead.heading(evening.title)).toBeVisible();
  await page.clock.setFixedTime(new Date('2026-07-11T12:00:08Z'));
  await page.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
  await expect(page.getByRole('status')).toContainText('2026-07-13');
  await expect(page.getByRole('searchbox')).toHaveValue('tomorrow');
  expect(reads).toBe(2);
  expect(week).toBe(1);
  await ahead.button('Back to forecast').click();
  await expect(page.locator('.day__date').first()).toHaveText('Sun 12');
  await expect(ahead.button('Browse 1 outing')).toBeFocused();
  expect(week).toBe(2);
});

test('requires activation and sends only public region choices to calendar APIs', async ({
  ahead,
  page,
}) => {
  const outgoing: string[] = [];
  const requestLinks: (string | undefined)[] = [];
  await page.route('https://data.calgary.ca/**', async (r) => {
    const headers = await r.request().allHeaders();
    outgoing.push(decodeURIComponent(r.request().url()));
    requestLinks.push(headers['cookie'], headers['referer']);
    return r.fulfill({
      headers: { 'access-control-allow-origin': '*' },
      json: [
        {
          title: 'Learn to skate',
          address: 'Central Square',
          more_info_url: 'https://venue.example/learn',
          all_dates: 'Jul 12 2026 6 - 8 p.m.',
        },
      ],
    });
  });
  await page.route('https://query.artsdata.ca/**', async (r) => {
    const headers = await r.request().allHeaders();
    outgoing.push(decodeURIComponent(r.request().url()));
    requestLinks.push(headers['cookie'], headers['referer']);
    return r.fulfill({
      headers: { 'access-control-allow-origin': '*' },
      json: {
        results: {
          bindings: [
            {
              name: { value: 'Live orchestra' },
              url: { value: 'https://venue.example/concert' },
              venue: { value: 'West Hall' },
              city: { value: 'Calgary' },
              start: { value: '2026-07-12T19:15:00-06:00' },
            },
          ],
        },
      },
    });
  });
  await setup(page);
  await ahead.button('Browse 10 outings').click();
  await page.getByRole('searchbox').fill('my very private request');
  await ahead.button('More calendars').click();
  const box = page.getByRole('region', { name: 'Public calendars' });
  await box.getByRole('combobox', { name: 'Area' }).selectOption({ label: 'Calgary' });
  await expect(box).toContainText('IP address');
  expect(outgoing).toHaveLength(0);
  await ahead.button('Check calendars').click();
  await expect(ahead.heading('Find outings')).toBeFocused();
  await expect(
    page.locator('og-discover header').getByText('Calgary', { exact: true }),
  ).toBeVisible();
  await page.getByRole('searchbox').fill('');
  await expect(ahead.heading('Live orchestra')).toBeVisible();
  await expect(page.getByRole('article').filter({ hasText: 'Live orchestra' })).toContainText(
    '7:15 pm',
  );
  const city = page.getByRole('article').filter({ hasText: 'Learn to skate' });
  await expect(city).toContainText('6:00 pm – 8:00 pm');
  await expect(
    city.getByRole('link', { name: 'Open Government Licence – City of Calgary' }),
  ).toBeVisible();
  await expect(page.locator('og-search-results')).not.toContainText(/min walk|Verified today/);
  await expect(page.getByRole('link', { name: 'Artsdata', exact: true })).toBeVisible();
  expect(outgoing).toHaveLength(2);
  expect(outgoing.join(' ')).toContain('Calgary');
  expect(outgoing.join(' ')).toContain('data.calgary.ca/resource/n625-9k5x.json');
  expect(outgoing.join(' ')).not.toMatch(/my very private request|Ada|43\.65|-79\.38|Toronto/);
  expect(requestLinks).toEqual([undefined, undefined, undefined, undefined]);
  await ahead.button('My schedule').click();
  await expect(ahead.heading(session.title)).toBeVisible();
});

test('opens saved structured events without executing scripts, requesting assets or uploading the file', async ({
  ahead,
  page,
}) => {
  const requests = await setup(page);
  await ahead.button('Browse 10 outings').click();
  await ahead.button('More calendars').click();
  await page.getByText('Open a calendar file', { exact: true }).click();
  const outside: string[] = [];
  page.on('request', (request) => {
    const url = new URL(request.url());
    if (url.hostname !== '127.0.0.1' || request.method() !== 'GET') outside.push(url.hostname);
  });
  const worker = page.waitForEvent('worker', (w) => w.url().includes('worker'));
  const event = {
    '@type': 'TheaterEvent',
    name: 'Outdoor play',
    startDate: evening.start,
    location: { name: 'River park' },
    url: 'https://theatre.example/play',
  };
  const html =
    '<img src="https://other.example/image"><script>throw Error()</script><script type="application/ld+json">' +
    JSON.stringify(event) +
    '</script>';
  await page.getByLabel('Calendar files', { exact: true }).setInputFiles([
    { name: 'listing.html', mimeType: 'text/html', buffer: Buffer.from(html) },
    { name: 'same.json', mimeType: 'application/json', buffer: Buffer.from(JSON.stringify(event)) },
    { name: 'broken.json', mimeType: 'application/json', buffer: Buffer.from('{') },
  ]);
  await worker;
  await expect(page.locator('og-discover header')).toContainText('1 file had no readable events');
  expect(outside).toEqual([]);
  await expect(page.getByRole('article')).toHaveCount(1);
  await expect(ahead.heading('Outdoor play')).toBeVisible();
  await expect(page.getByRole('link', { name: /See the listing/ })).toHaveAttribute(
    'href',
    event.url,
  );
  await expect(page.getByRole('article')).not.toContainText('Verified today');
  expect(requests).toEqual(['?days=7']);
});

test('offers more calendars on an empty week without connecting and updates when a feed arrives', async ({
  ahead,
  page,
}) => {
  const outgoing: string[] = [];
  page.on('request', (req) => {
    const url = new URL(req.url());
    if (url.protocol === 'https:') outgoing.push(url.hostname);
  });
  let reads = 0;
  await page.route('**/api/forecast?days=7', (r) =>
    r.fulfill({
      json: [
        {
          ...day,
          picks: [],
          checkedCount: 0,
          optionCount: 0,
          awaitingCalendars: true,
          recheckAfterSeconds: 20,
        },
      ],
    }),
  );
  await page.route('**/api/discovery?days=7', (r) =>
    r.fulfill({
      json:
        reads++ === 0
          ? { ...listings, checkedCount: 0, events: [], awaitingCalendars: true }
          : listings,
    }),
  );
  await page.goto('/ahead');
  await expect(page.getByRole('status')).toContainText('update automatically');
  await ahead.button('Find outings').click();
  const menu = page.getByRole('region', { name: 'Public calendars' });
  await expect(menu).toBeVisible();
  await menu.getByRole('combobox', { name: 'Area' }).selectOption({ label: 'Edmonton' });
  await expect(menu).toContainText('City of Edmonton');
  await expect(ahead.button('Check calendars')).toBeEnabled();
  await expect(page.locator('og-discover header')).toContainText('update automatically');
  await page.clock.setFixedTime(new Date('2026-07-11T12:00:21Z'));
  await page.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
  await expect(ahead.heading(session.title)).toBeVisible();
  await expect(menu.getByRole('combobox', { name: 'Area' })).toHaveValue('Edmonton');
  await expect(page.locator('og-discover header')).not.toContainText('update automatically');
  expect(reads).toBe(2);
  expect(outgoing).toEqual([]);
});

test('allows an early stop during an all-category search and keeps the partial listing actionable', async ({
  ahead,
  page,
}) => {
  const domains: string[] = [];
  await page.clock.setFixedTime(new Date(listings.asOf));
  await page.route('**/calendars/*-v1.json', (route) =>
    route.fulfill({
      json: { version: 1, asOf: listings.asOf, count: 0, events: [] },
    }),
  );
  await page.route('**/toronto-v1.json', (route) =>
    route.fulfill({
      json: {
        version: 1,
        asOf: listings.asOf,
        count: 1,
        events: [
          {
            details: {
              title: 'Leisure skate',
              provider: 'Toronto recreation',
              venue: 'Arena',
              url: 'https://www.toronto.ca/arena',
              audience: 'All ages',
              minAge: 0,
              maxAge: 120,
              price: 0,
            },
            times: [[session.start, session.end]],
          },
        ],
      },
    }),
  );
  await page.route('https://query.artsdata.ca/**', (r) =>
    r.fulfill({
      headers: { 'access-control-allow-origin': '*' },
      json: { results: { bindings: [] } },
    }),
  );
  await page.route('https://staging.toronto.togather.foundation/**', (r) => {
    domains.push(new URL(r.request().url()).searchParams.get('domain') ?? '');
    return r.fulfill({
      headers: { 'access-control-allow-origin': '*' },
      json: {
        items: [
          {
            '@type': 'Event',
            'sel:licenseStatus': 'cc0',
            license: 'https://creativecommons.org/publicdomain/zero/1.0/',
            url: 'https://venue.example/show',
            startDate: '2026-07-11T15:00:00-04:00',
            name: 'Live in the park',
            location: { name: 'The park', address: { addressLocality: 'Toronto' } },
          },
        ],
        next_cursor: 'cursor',
      },
    });
  });
  await setup(page);
  await ahead.button('Browse 10 outings').click();
  await ahead.button('More calendars').click();
  const box = page.getByRole('region', { name: 'Public calendars' });
  await box.getByRole('combobox', { name: 'Area' }).selectOption({ label: 'Greater Toronto' });
  await box.getByRole('combobox', { name: 'Calendar', exact: true }).selectOption('all');
  await expect(box).toContainText('seven categories');
  await expect(box).toContainText(
    'Toronto recreation and library, Brampton Library, Oakville Public Library and Ajax Public Library',
  );
  await ahead.button('Check calendars').click();
  await expect(box.getByRole('status')).toContainText('2 listings found');
  await ahead.button('View results so far').click();
  await expect(ahead.heading('Leisure skate')).toBeVisible();
  await expect(ahead.heading('Live in the park')).toBeVisible();
  await expect(page.locator('og-discover header')).toContainText('partial list');
  await expect(
    page
      .getByRole('article', { name: 'Live in the park' })
      .getByRole('link', { name: /See the listing/ }),
  ).toHaveAttribute('href', 'https://venue.example/show');
  expect(domains).toEqual(['music']);
  await ahead.button('My schedule').click();
  await expect(ahead.heading(session.title)).toBeVisible();
});

test('loads one more public page on request, preserving the search and earlier listings', async ({
  ahead,
  page,
}) => {
  await page.clock.setFixedTime(new Date(listings.asOf));
  const cursors: (string | null)[] = [];
  let artsRequests = 0;
  await page.route('https://query.artsdata.ca/**', (route) => {
    artsRequests++;
    return route.fulfill({
      headers: { 'access-control-allow-origin': '*' },
      json: { results: { bindings: [] } },
    });
  });
  await page.route('https://staging.toronto.togather.foundation/**', (route) => {
    const request = route.request();
    const url = new URL(request.url());
    expect(url.pathname).toBe('/api/v1/events');
    expect(url.search).not.toContain('garden');
    expect(request.headers()['cookie']).toBeUndefined();
    expect(request.headers()['referer']).toBeUndefined();
    const cursor = url.searchParams.get('after');
    cursors.push(cursor);
    return route.fulfill({
      headers: { 'access-control-allow-origin': '*' },
      json: {
        items: [
          {
            '@type': 'Event',
            'sel:licenseStatus': 'cc0',
            license: 'https://creativecommons.org/publicdomain/zero/1.0/',
            url: 'https://venue.example/show',
            startDate: '2026-07-11T15:00:00-04:00',
            name: cursor ? 'Garden concert' : 'Garden party',
            location: { name: 'The park', address: { addressLocality: 'Toronto' } },
          },
        ],
        next_cursor: cursor ? null : 'more/2&x=y',
      },
    });
  });
  const calls = await setup(page);
  await ahead.button('Browse 10 outings').click();
  await ahead.button('More calendars').click();
  const picker = page.getByRole('region', { name: 'Public calendars' });
  await picker.getByRole('combobox', { name: 'Area' }).selectOption({ label: 'Greater Toronto' });
  await picker.getByRole('combobox', { name: 'Calendar', exact: true }).selectOption('music');
  await ahead.button('Check calendars').click();
  await expect(ahead.heading('Garden party')).toBeVisible();
  const search = page.getByRole('searchbox');
  await search.fill('garden');
  const more = ahead.button('Check next Togather page');
  await more.click();
  await ahead.button('Stop checking').click();
  await expect(ahead.heading('Garden party')).toBeVisible();
  expect(cursors).toEqual([null]);
  await page.clock.setFixedTime(new Date(Date.parse(listings.asOf) + 11_000));
  await more.press('Enter');
  await expect(ahead.heading('Garden concert')).toBeVisible();
  await expect(ahead.heading('Garden party')).toBeVisible();
  await expect(ahead.heading('Find outings')).toBeFocused();
  await expect(page.locator('og-discover header')).toContainText('Added 1 listing.');
  await expect(more).toHaveCount(0);
  await expect(search).toHaveValue('garden');
  expect(cursors).toEqual([null, 'more/2&x=y']);
  expect(artsRequests).toBe(1);
  expect(calls).toEqual(['?days=7']);
});

test('builds a different outing each day from local matches with no extra API requests', async ({
  ahead,
  page,
}) => {
  const calls = await setup(page);
  await page.route(
    '**/api/discovery?days=7',
    (r) =>
      r.fulfill({
        json: {
          ...listings,
          events: [
            session,
            { ...evening, title: 'Afternoon concert', start: '2026-07-11T14:15:00-04:00' },
            { ...session, start: '2026-07-12T16:00:00-04:00', end: '2026-07-12T17:00:00-04:00' },
          ],
        },
      }),
    { times: 1 },
  );
  await ahead.button('Browse 10 outings').click();
  await ahead.button('Filters').click();
  const sort = page.getByRole('combobox', { name: 'Sort by' });
  await sort.selectOption('daily');
  const articles = page.getByRole('article');
  await expect(articles).toHaveCount(2);
  await expect(articles.first()).toContainText('Afternoon concert');
  await expect(articles.last()).toContainText('Garden workshop');
  await expect(page.getByRole('status')).toContainText('One per day from 3 matches');
  await ahead.button('Free only').click();
  await expect(articles).toHaveCount(2);
  await expect(articles.first()).toContainText('Garden workshop');
  await expect(articles.last()).toContainText('Garden workshop');
  expect(calls).toEqual([]);
  expect(await ahead.accessibilityIssues()).toEqual([]);
});

// Traces to: L2-110, L2-111
test('orders outings by price or occasion on this device', async ({ ahead, page }) => {
  const calls = await setup(page);
  await page.route(
    '**/api/discovery?days=7',
    (r) =>
      r.fulfill({
        json: {
          ...listings,
          events: [
            session,
            {
              ...evening,
              title: 'Afternoon concert',
              start: '2026-07-11T14:15:00-04:00',
              price: 18,
            },
            {
              ...session,
              title: 'Leisure swim',
              category: 'Swimming',
              price: 3,
              start: '2026-07-12T16:00:00-04:00',
              end: '2026-07-12T17:00:00-04:00',
            },
          ],
        },
      }),
    { times: 1 },
  );
  await ahead.button('Browse 10 outings').click();
  await ahead.button('Filters').click();
  const sort = page.getByRole('combobox', { name: 'Sort by' });
  const titles = page.getByRole('article').getByRole('heading');
  await sort.selectOption({ label: 'Highest Price' });
  await expect(titles).toHaveText(['Afternoon concert', 'Leisure swim', 'Garden workshop']);
  await sort.selectOption({ label: 'Lowest Price' });
  await expect(titles).toHaveText(['Garden workshop', 'Leisure swim', 'Afternoon concert']);
  await sort.selectOption({ label: 'Memorable' });
  await expect(titles).toHaveText(['Afternoon concert', 'Garden workshop', 'Leisure swim']);
  await sort.selectOption({ label: 'Casual' });
  await expect(titles).toHaveText(['Leisure swim', 'Garden workshop', 'Afternoon concert']);
  expect(calls).toEqual([]);
  expect(await ahead.accessibilityIssues()).toEqual([]);
});

test('scrolls a long period as one virtual list and keeps a focused card while scrolling', async ({
  ahead,
  page,
}) => {
  await setup(page);
  await page.route('**/api/discovery?days=7', (r) =>
    r.fulfill({
      json: {
        ...listings,
        checkedCount: 400,
        events: Array.from({ length: 400 }, (_, index) => ({
          ...session,
          title: 'Swim ' + String(index).padStart(3, '0'),
        })),
      },
    }),
  );
  await ahead.button('Browse 10 outings').click();
  const items = results(page).getByRole('listitem');
  await expect(items.first()).toHaveAttribute('aria-setsize', '400');
  expect(await items.count()).toBeLessThanOrEqual(60);
  await expect(page.getByRole('button', { name: /Show more/ })).toHaveCount(0);
  const link = items.first().getByRole('link').first();
  await link.focus();
  await toBottom(page);
  await expect(ahead.heading('Swim 399')).toBeVisible();
  await expect(items.last()).toHaveAttribute('aria-posinset', '400');
  await expect(link).toBeFocused();
  expect(await items.count()).toBeLessThanOrEqual(60);
  // Tab moves to the next card in order, not to the cards near the bottom.
  const second = page.getByRole('article', { name: 'Swim 001' });
  for (let i = 0; i < 6 && !(await second.evaluate((a) => a.contains(document.activeElement))); i++)
    await page.keyboard.press('Tab');
  // Its score comes first, then its listing link.
  await expect(second.getByRole('button', { name: /not enough to score/ })).toBeFocused();
  await expect(second).toBeInViewport();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(390);
  expect(await ahead.accessibilityIssues()).toEqual([]);
});
