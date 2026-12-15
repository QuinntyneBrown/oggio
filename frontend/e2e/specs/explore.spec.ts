// Acceptance Test
// Traces to: L2-072, L2-073, L2-086
// Description: Both public entry points work without a household or an Oggio API.
import { expect, test } from '@playwright/test';
import { accessibilityIssues } from '../pages/screen';

for (const path of ['/explore', '/static-calendars/']) {
  test(
    'opens public calendars and searches locally with no account at ' + path,
    async ({ page, context }) => {
      const standalone = path === '/static-calendars/';
      await page.setViewportSize({ width: standalone ? 320 : 1024, height: 800 });
      await page.emulateMedia({ colorScheme: standalone ? 'dark' : 'light' });
      await page.clock.setFixedTime(new Date('2026-12-14T16:00:00Z'));
      const requests: string[] = [];
      const errors: string[] = [];
      page.on('pageerror', (error) => errors.push(error.message));
      page.on('console', (message) => {
        if (message.type() === 'error') errors.push(message.text());
      });
      await page.route('**/*', async (route) => {
        const request = route.request();
        const url = new URL(request.url());
        if (url.hostname === '127.0.0.1' && !url.pathname.startsWith('/api/'))
          return route.continue();
        requests.push(url.hostname);
        if (url.hostname !== 'query.artsdata.ca') return route.abort();
        expect(request.headers()['cookie']).toBeUndefined();
        expect(request.headers()['referer']).toBeUndefined();
        return route.fulfill({
          headers: { 'access-control-allow-origin': '*' },
          json: {
            results: {
              bindings: [
                {
                  city: { value: 'Vancouver' },
                  name: { value: 'Community theatre' },
                  url: { value: 'https://example.org/event' },
                  venue: { value: 'Arena' },
                  start: { value: '2026-12-26T14:00:00-08:00' },
                },
              ],
            },
          },
        });
      });
      await page.goto(path);
      await expect(page.getByRole('heading', { name: 'Find local events' })).toBeVisible();
      await expect(page.getByRole('link', { name: 'Back to Oggio' })).toHaveCount(
        standalone ? 0 : 1,
      );
      await page
        .getByRole('combobox', { name: 'Area', exact: true })
        .selectOption({ label: 'Vancouver & Lower Mainland' });
      await expect(page.getByText(/your IP address/)).toBeVisible();
      expect(requests).toEqual([]);
      expect(await accessibilityIssues(page)).toEqual([]);
      await page.getByRole('button', { name: 'Check calendars' }).click();
      await expect(page.getByRole('article')).toHaveCount(1);
      await page.getByRole('searchbox').fill('theatre on Christmas Day');
      await expect(page.getByText(/Nothing matches/)).toBeVisible();
      await page.getByRole('searchbox').fill('theatre Dec 25–27 except Christmas Day');
      await expect(page.getByRole('heading', { name: 'Community theatre' })).toBeVisible();
      await expect(page.getByText('My schedule')).toHaveCount(0);
      await expect(page.getByRole('button', { name: 'Ask on-device AI' })).toBeVisible();
      expect(
        await page.evaluate(() => document.body.scrollWidth - window.innerWidth),
      ).toBeLessThanOrEqual(0);
      expect(await accessibilityIssues(page)).toEqual([]);
      expect(requests).toEqual(['query.artsdata.ca']);
      expect(await context.cookies()).toEqual([]);
      expect(await page.evaluate(() => [localStorage.length, sessionStorage.length])).toEqual([
        0, 0,
      ]);
      expect(errors).toEqual([]);
    },
  );
}

test('an unavailable account service still leaves a local file search', async ({ page }) => {
  await page.clock.setFixedTime(new Date('2026-12-14T16:00:00Z'));
  const requests: string[] = [];
  await page.route('**/api/**', (r) => {
    requests.push(new URL(r.request().url()).pathname);
    return r.fulfill({ status: 503 });
  });
  await page.goto('/today');
  await page.getByRole('link', { name: 'Browse public events' }).click();
  await expect(page).toHaveURL('/explore');
  // Opening Today asks for the household and the picks together. Public search asks for neither.
  expect(requests.splice(0).sort()).toEqual(['/api/household', '/api/today']);
  await page.getByText('Open a calendar file').click();
  await page.getByLabel('Calendar files').setInputFiles({
    name: 'calendar.jsonld',
    mimeType: 'application/ld+json',
    buffer: Buffer.from(
      JSON.stringify({
        '@type': 'Event',
        name: 'Pottery class',
        startDate: '2026-12-16T19:00:00Z',
        location: { name: 'Clay studio' },
        url: 'https://example.org/class',
      }),
    ),
  });
  await expect(page.getByRole('article', { name: 'Pottery class' })).toBeVisible();
  expect(requests).toEqual([]);
});

test('searches the shared Toronto file without a session or a cross-site request', async ({
  page,
  context,
  baseURL,
}) => {
  await page.clock.setFixedTime(new Date('2026-12-14T16:00:00Z'));
  await context.addCookies([{ name: 'consent-test', value: 'must-stay-private', url: baseURL! }]);
  const calls: string[] = [];
  const origin = new URL(baseURL!).origin;
  await page.route('**/*', async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    if (
      url.origin === origin &&
      !url.pathname.startsWith('/api/') &&
      url.pathname !== '/toronto-v1.json'
    )
      return route.continue();
    calls.push(url.origin + url.pathname + url.search);
    if (url.origin !== origin || url.pathname !== '/toronto-v1.json') return route.abort();
    expect((await request.allHeaders())['cookie']).toBeUndefined();
    expect(request.headers()['referer']).toBeUndefined();
    return route.fulfill({
      json: {
        version: 1,
        count: 1,
        asOf: '2026-12-14T14:00:00+00:00',
        events: [
          {
            details: {
              title: 'Paper workshop',
              provider: 'Toronto Public Library',
              venue: 'Branch',
              url: 'https://tpl.bibliocommons.com/events/1',
              audience: 'Ages 6–12',
              price: 0,
              minAge: 6,
              maxAge: 12,
              category: 'Arts',
            },
            times: [['2026-12-17T13:00:00-05:00', '2026-12-17T14:00:00-05:00']],
          },
        ],
      },
    });
  });
  await page.goto('/explore');
  await page
    .getByRole('combobox', { name: 'Area', exact: true })
    .selectOption({ label: 'Greater Toronto' });
  await expect(page.getByRole('combobox', { name: 'Calendar', exact: true })).toHaveValue('city');
  await expect(page.getByText(/No other site is contacted/)).toBeVisible();
  expect(calls).toEqual([]);
  await page.getByRole('button', { name: 'Check calendars' }).click();
  await expect(page.getByRole('article')).toHaveCount(1);
  await page.getByRole('searchbox').fill('free crafts for ages 4 and 8');
  await expect(page.getByText(/Nothing matches/)).toBeVisible();
  await page.getByRole('searchbox').fill('free crafts for age 8');
  await expect(page.getByRole('heading', { name: 'Paper workshop' })).toBeVisible();
  await expect(page.getByRole('article')).not.toContainText('Verified today');
  expect(calls).toEqual([origin + '/toronto-v1.json']);
  expect(await accessibilityIssues(page)).toEqual([]);
});

test('changes libraries without contacting the publisher or carrying the last city into the next search', async ({
  page,
}) => {
  await page.clock.setFixedTime(new Date('2026-12-14T16:00:00Z'));
  const calls: string[] = [];
  await page.route('**/*', async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    if (
      url.hostname === '127.0.0.1' &&
      !url.pathname.startsWith('/calendars/') &&
      !url.pathname.startsWith('/api/')
    )
      return route.continue();
    calls.push(url.pathname);
    const brampton = url.pathname === '/calendars/brampton-v1.json';
    if (!brampton && url.pathname !== '/calendars/waterloo-v1.json') return route.abort();
    expect((await request.allHeaders())['cookie']).toBeUndefined();
    expect(request.headers()['referer']).toBeUndefined();
    return route.fulfill({
      json: {
        version: 1,
        asOf: '2026-12-14T15:00:00Z',
        count: 1,
        events: [
          {
            details: {
              title: brampton ? 'Block building' : 'Winter board games',
              provider: brampton ? 'Brampton Library' : 'Waterloo Public Library',
              venue: 'Branch',
              url: brampton
                ? 'https://bramlib.libnet.info/event/1'
                : 'https://calendar.wpl.ca/event/2',
              audience: 'Ages 6–12',
              minAge: 6,
              maxAge: 12,
              price: null,
            },
            times: [['2026-12-16T14:00:00-05:00', '2026-12-16T15:00:00-05:00']],
          },
        ],
      },
    });
  });
  await page.goto('/explore');
  const area = page.getByRole('combobox', { name: 'Area', exact: true });
  const calendar = page.getByRole('combobox', { name: 'Calendar', exact: true });
  await area.selectOption({ label: 'Greater Toronto' });
  await expect(page.getByText(/up to 500 sessions/)).toHaveCount(0);
  await expect(calendar.getByRole('option', { name: 'Ajax Public Library' })).toHaveCount(1);
  await calendar.selectOption('brampton');
  await expect(page.getByText(/up to 500 sessions/)).toBeVisible();
  await page.getByText('Local calendars to open directly').click();
  const full = page.getByRole('link', { name: /Brampton Library/ });
  await expect(full).toHaveAttribute('href', 'https://bramlib.libnet.info/events');
  await expect(full).toHaveAttribute('rel', 'noopener noreferrer');
  await expect(page.getByRole('link', { name: /Mississauga Drop-In/ })).toHaveAttribute(
    'href',
    'https://mississaugadropin.com/',
  );
  await expect(page.getByText(/No other site is contacted/)).toBeVisible();
  expect(calls).toEqual([]);
  await page.getByRole('button', { name: 'Check calendars' }).click();
  await expect(page.getByRole('article', { name: 'Block building' })).toContainText(
    'Brampton Library · Communico',
  );
  await page.getByRole('button', { name: 'Change calendar' }).click();
  await area.selectOption({ label: 'Kitchener, Waterloo & Guelph' });
  await expect(calendar).toHaveValue('all');
  await expect(calendar.getByRole('option', { name: 'Brampton Library' })).toHaveCount(0);
  await expect(calendar.getByRole('option', { name: 'Cambridge Public Library' })).toHaveCount(1);
  await calendar.selectOption('waterloo');
  await expect(full).toHaveCount(0);
  await expect(page.locator('a[href="https://calendar.wpl.ca/events"]')).toHaveCount(1);
  await page.getByRole('button', { name: 'Check calendars' }).click();
  await expect(page.getByRole('article', { name: 'Winter board games' })).toContainText(
    'Waterloo Public Library',
  );
  await expect(page.getByRole('article', { name: 'Block building' })).toHaveCount(0);
  await page.getByRole('searchbox').fill('for age 4');
  await expect(page.getByText(/Nothing matches/)).toBeVisible();
  await page.getByRole('button', { name: 'Change calendar' }).click();
  await area.selectOption({ label: 'London & Middlesex' });
  await calendar.selectOption('middlesex');
  await expect(page.getByText(/No other site is contacted/)).toContainText(
    'Middlesex County Library',
  );
  expect(calls).toEqual(['/calendars/brampton-v1.json', '/calendars/waterloo-v1.json']);
  expect(await accessibilityIssues(page)).toEqual([]);
});

test('a saved live event directory stays on the device and reports limited coverage', async ({
  page,
}) => {
  const connections: string[] = [];
  await page.clock.setFixedTime(new Date('2026-12-14T16:00:00Z'));
  await page.route('**/*', (r) => {
    const url = new URL(r.request().url());
    if (url.hostname === '127.0.0.1' && !url.pathname.startsWith('/api/')) return r.continue();
    connections.push(url.hostname);
    return r.abort();
  });
  await page.goto('/static-calendars/');
  await page
    .getByRole('combobox', { name: 'Area', exact: true })
    .selectOption({ label: 'Greater Toronto' });
  await page.getByText('Open a calendar file').click();
  const source = page.getByRole('link', { name: /Has Things JSON/ });
  await expect(source).toHaveAttribute(
    'href',
    'https://toronto.hasthings.com/feeds/events.json?days=30',
  );
  await expect(source).toHaveAttribute('rel', 'noopener noreferrer');
  const show = {
    id: 'show',
    title: 'Theatre in the park',
    status: 'scheduled',
    venue: { name: 'Central Park' },
    startTimeKnown: true,
    startsAt: '2026-12-17T00:00:00Z',
    url: 'https://toronto.hasthings.com/events/park',
    ageRestriction: 'All ages',
  };
  await page.getByLabel('Calendar files').setInputFiles({
    name: 'events.json',
    mimeType: 'application/json',
    buffer: Buffer.from(
      JSON.stringify({
        city: {
          url: 'https://toronto.hasthings.com',
          timezone: 'America/Toronto',
          countryCode: 'CA',
        },
        license: {
          name: 'ODbL 1.0',
          url: 'https://opendatacommons.org/licenses/odbl/1-0/',
          attribution: 'Data: Has Things (hasthings.com)',
        },
        generatedAt: '2026-12-14T15:00:00Z',
        windowDays: 30,
        truncated: true,
        count: 2,
        items: [show, { ...show, id: 'second', title: 'Late show', status: 'sold-out' }],
      }),
    ),
  });
  await expect(page.getByText(/Has Things returned a partial list/)).toBeVisible();
  await page.getByRole('searchbox').fill('for age 6');
  const card = page.getByRole('article');
  await expect(card).toHaveCount(1);
  await expect(card).toContainText('Theatre in the park');
  await expect(card).toContainText('Data: Has Things (hasthings.com)');
  await expect(card.getByRole('link', { name: 'ODbL 1.0' })).toHaveAttribute(
    'href',
    'https://opendatacommons.org/licenses/odbl/1-0/',
  );
  expect(connections).toEqual([]);
});
