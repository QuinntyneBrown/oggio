// Acceptance Test
// Traces to: L2-041, L2-073, L2-080, L2-085, L2-086, L2-110, L2-111, L2-112
// Description: Outing search stays usable at 320 px and 200% zoom in each theme, to the last result.
import type { DiscoveryEvent } from '@oggio/api';
import type { Page } from '@playwright/test';
import { hold } from '../fixtures/announcements';
import { day } from '../fixtures/day';
import { household } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import {
  appearances,
  expectReadable,
  expectReflow,
  reflowSizes,
  setView,
} from '../fixtures/reflow';

const long = 'Saturday drop-in: build, paint and tell stories with the Children’s Festival team';
const events: DiscoveryEvent[] = Array.from({ length: 40 }, (_, i) => ({
  title: i % 10 ? `Craft club ${i}` : `${long} ${i}`,
  venue: 'St-Laurent branch, Ottawa Public Library, Community Room B, lower level',
  url: 'https://booking.biblioottawalibrary.ca/en/events/' + i,
  start: `2026-07-${12 + (i % 6)}T14:00:00-04:00`,
  end: i % 3 ? `2026-07-${12 + (i % 6)}T15:15:00-04:00` : null,
  minutes: 10 + (i % 15),
  price: i % 4 === 0 ? null : i % 4 === 1 ? 0 : 12.5,
  category: 'Crafts',
  interests: [],
  provider: 'Ottawa Public Library',
  audience: 'Families with children',
  minAge: 0,
  maxAge: 120,
  verifiedToday: i % 2 === 0,
  confidence: 'Likely',
}));

async function listings(page: Page) {
  await page.addInitScript(() =>
    Object.defineProperty(window, 'LanguageModel', { value: undefined }),
  );
  await page.route('**/api/household', (route) => route.fulfill({ json: household() }));
  await page.route('**/api/forecast**', (route) =>
    route.fulfill({ json: [{ ...day, optionCount: events.length }] }),
  );
  await page.route('**/api/discovery**', (route) =>
    route.fulfill({
      json: {
        asOf: '2026-07-11T08:00:00-04:00',
        days: 7,
        travel: 'drive',
        travelLimit: 25,
        timeZone: 'America/Toronto',
        checkedCount: 60,
        events,
      },
    }),
  );
}

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(async ({ page }) => {
        await setView(page, size, appearance);
        await listings(page);
      });
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      test('loading, failing, filters and no matches', async ({ ahead, page }) => {
        const { search } = ahead;
        await page.route('**/api/discovery**', (route) => route.fulfill({ status: 503 }), {
          times: 1,
        });
        const loaded = await hold(page, '**/api/discovery**');
        await ahead.open();
        await ahead.button('Browse 40 outings').press('Enter');
        await expect(ahead.text('Checking calendars…')).toBeVisible();
        expect(await ahead.colourScheme()).toBe(theme);
        const ways = { 'Back to forecast': ahead.button('Back to forecast') };
        await expectReflow(ahead, 'Loading', ways);
        expect(await ahead.accessibilityIssues()).toEqual([]);
        loaded();
        await expect(ahead.alert).toBeVisible();
        await expectReflow(ahead, 'Failed', { ...ways, 'Try again': ahead.button('Try again') });
        expect(await ahead.accessibilityIssues()).toEqual([]);
        await ahead.button('Try again').press('Enter');

        await expect(search.box).toBeVisible();
        const closed = {
          ...ways,
          'More calendars': ahead.button('More calendars'),
          search: search.box,
          Filters: search.filters,
        };
        await expectReflow(ahead, 'Results', closed);
        expect(await ahead.accessibilityIssues()).toEqual([]);

        await search.filters.press('Enter');
        const open = {
          ...closed,
          'each choice': search.choices,
          'Free only': ahead.button('Free only'),
          'Within 15 min': ahead.button('Within 15 min'),
          'Clear filters': ahead.button('Clear filters'),
        };
        await expectReflow(ahead, 'Open filters', open);
        expect(await search.cutChoices(), 'every filter and order').toEqual([]);
        await search.sort.selectOption('price-high');
        await search.day.selectOption({ index: 3 });
        await search.time.selectOption('morning');
        await expect(search.outcome).toContainText('Nothing matches');
        await expectReflow(ahead, 'No matches', open);
        await expectReadable(search.outcome.getByRole('paragraph'), 'No matches');
        expect(await ahead.accessibilityIssues()).toEqual([]);

        // Closed filters leave a line saying what is still applied, with the order.
        await search.filters.press('Enter');
        await expect(search.applied).toContainText(/highest price/i);
        await expectReadable(search.applied, 'Applied filters');
        await expectReflow(ahead, 'Closed filters', closed);
      });

      test('a search without on-device help', async ({ ahead }) => {
        const { search } = ahead;
        await ahead.open();
        await ahead.button('Browse 40 outings').press('Enter');
        await search.box.fill('craft');
        await ahead.button('Ask on-device AI').press('Enter');
        await expect(search.outcome).toContainText('No compatible AI');
        await expectReflow(ahead, 'No on-device search', {
          search: search.box,
          'Ask on-device AI': ahead.button('Ask on-device AI'),
          Filters: search.filters,
          'Clear filters': ahead.button('Clear filters'),
        });
        await expectReadable(search.outcome.getByRole('paragraph').first(), 'No on-device search');
        expect(await ahead.accessibilityIssues()).toEqual([]);
      });

      test('every result by keyboard, down to the last and back', async ({ ahead, page }) => {
        const { search } = ahead;
        await ahead.open();
        await ahead.button('Browse 40 outings').press('Enter');
        await expect(search.results.first()).toBeVisible();
        await search.results.first().getByRole('link').first().focus();
        const visited = new Set<number>();
        // Each card has three links. Tab through them all, until focus leaves the list.
        for (let press = 0; press < 200; press++) {
          const { position, hidden } = await search.focusedResult();
          if (!position) break;
          expect(hidden, `result ${position}`).toEqual([]);
          visited.add(position);
          await page.keyboard.press('Tab');
        }
        expect([...visited]).toEqual(events.map((_, i) => i + 1));
        await expectReflow(ahead, 'Last results', {});
        expect(await ahead.accessibilityIssues()).toEqual([]);
        await page.keyboard.press('Shift+Tab');
        expect((await search.focusedResult()).hidden).toEqual([]);
      });
    });
  }
}
