// Acceptance Test
// Traces to: L2-040, L2-041, L2-042, L2-073, L2-074, L2-086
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
    async ({ home, page }) => {
      await page.setViewportSize({ width, height: 844 });
      await page.emulateMedia({ colorScheme: width === 1280 || width === 390 ? 'dark' : 'light' });
      const calls = await setup(page);
      await expect(home.button('Browse 10 outings')).toBeVisible();
      expect(calls).toEqual([]);
      const worker = page.waitForEvent('worker');
      await page.getByRole('button', { name: /View outing for Tomorrow/ }).click();
      await worker;
      await expect(home.heading('Find outings')).toBeFocused();
      await expect(home.heading(evening.title)).toBeVisible();
      await expect(page.getByRole('article')).toHaveCount(1);
      await expect(page.getByRole('article')).toContainText('6:00 pm · end unlisted');
      await expect(page.getByRole('article')).toContainText('Check price');
      if (width < 768) await home.go('Filters');
      await expect(page.getByRole('combobox', { name: 'Day' })).toHaveValue('2026-07-12');
      await home.go('Free only');
      await expect(page.getByRole('status')).toContainText('Nothing matches');
      await home.go('Clear filters');
      await expect(page.getByRole('article')).toHaveCount(8);
      await expect(page.getByRole('article').first()).toContainText('2:00 pm – 3:15 pm');
      await home.go('Show more (2 left)');
      await expect(page.getByRole('article')).toHaveCount(10);
      await expect(home.heading('Craft club 6')).toBeFocused();
      const search = page.getByRole('searchbox');
      await search.fill('concert');
      await expect(page.getByRole('article')).toHaveCount(1);
      await page.getByRole('combobox', { name: 'Time' }).selectOption('morning');
      await expect(page.getByRole('status')).toContainText('Nothing matches');
      await page.getByRole('combobox', { name: 'Time' }).selectOption('evening');
      await expect(home.heading('Piano concert')).toBeVisible();
      expect(calls).toEqual(['?days=7']);
      expect(page.url()).toMatch(/\/ahead$/);
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      expect(await home.accessibilityIssues()).toEqual([]);
      await home.go('Back to forecast');
      await expect(home.button('Browse 10 outings')).toBeFocused();
      await page.getByRole('tab', { name: 'Next 30 days' }).click();
      await home.go('Find outings');
      await expect(page.getByRole('article')).toHaveCount(8);
      expect(calls).toEqual(['?days=7', '?days=30']);
    },
  );
}

test('falls back without a worker or installed model and never navigates to an unsafe URL', async ({
  home,
  page,
}) => {
  await page.addInitScript(() => {
    Object.defineProperty(window, 'Worker', { value: undefined });
    Object.defineProperty(window, 'LanguageModel', { value: undefined });
  });
  const requests = await setup(page);
  await home.go('Browse 10 outings');
  await page.getByRole('searchbox').fill('garden');
  await home.go('Ask on-device AI');
  await expect(page.getByRole('status')).toContainText('No compatible AI');
  await expect(home.heading(session.title)).toBeVisible();
  expect(requests).toEqual(['?days=7']);
  await home.go('Back to forecast');
  await page.route(
    '**/api/discovery**',
    (r) =>
      r.fulfill({ json: { ...listings, events: [{ ...session, url: 'javascript:alert(1)' }] } }),
    { times: 1 },
  );
  await home.go('Browse 10 outings');
  await expect(page.getByText('We couldn’t load nearby outings.')).toBeVisible();
  await expect(page.getByRole('article')).toHaveCount(0);
  await home.go('Try again');
  await expect(home.heading(session.title)).toBeVisible();
});

test('uses only actual matches from a structured model response and clears them on edit', async ({
  home,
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
  await home.go('Browse 10 outings');
  const search = page.getByRole('searchbox');
  await search.fill('something melodic');
  await expect(page.getByRole('status')).toContainText('Nothing matches');
  await home.go('Ask on-device AI');
  await expect(home.heading(evening.title)).toBeVisible();
  await home.go('Use exact search');
  await expect(page.getByRole('status')).toContainText('Nothing matches');
  await home.go('Ask on-device AI');
  await expect(home.heading(evening.title)).toBeVisible();
  await search.fill('garden');
  await expect(home.heading(session.title)).toBeVisible();
  await expect(home.heading(evening.title)).toHaveCount(0);
  expect(requests).toEqual(['?days=7']);
});
