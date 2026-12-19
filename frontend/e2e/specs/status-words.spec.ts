// Acceptance Test
// Traces to: L2-042, L2-043, L2-089
// Description: Confidence, checks and prices are told apart without colour.
import type { Day } from '@oggio/api';
import { day } from '../fixtures/day';
import { expect, test } from '../fixtures/pages';
import { openToday } from '../fixtures/today';

const levels = ['Verified', 'Likely', 'Early look'] as const;

test('the calendar marks each confidence with its own number of dots', async ({ ahead, page }) => {
  const days: Day[] = Array.from({ length: 30 }, (_, i) => ({
    ...day,
    confidence: levels[i % 3],
    date: new Date(Date.UTC(2026, 5, 13 + i)).toISOString().slice(0, 10),
    picks: day.picks.map((pick) => ({ ...pick, confidence: levels[i % 3] })),
  }));
  await page.route('**/api/household', (route) =>
    route.fulfill({ json: { steps: [], next: null } }),
  );
  await page.route('**/api/forecast**', (route) => route.fulfill({ json: days }));
  await ahead.open();
  await ahead.month.click();
  // The first three dates cover each level, and choosing one must not change its mark.
  for (const at of [0, 1, 2]) {
    await ahead.picker.getByRole('button').nth(at).click();
    const { key, dates } = await ahead.marks();
    expect(key.map((mark) => mark.means)).toEqual(levels);
    expect(new Set(key.map((mark) => mark.width)).size).toBe(3);
    expect(dates.slice(0, 3)).toEqual(key);
    // The chosen day says its level in words.
    await expect(ahead.detail.getByText(levels[at], { exact: true })).toBeVisible();
  }
});

test('Today says in words whether a listing was checked and whether it is free', async ({
  today,
  page,
}) => {
  await openToday(page, 'one');
  // Whether the listing was checked is in the ⋯ menu of a pick strip.
  await today.openMenu('Animal tales storytime');
  await expect(today.text('Verified today')).toBeVisible();
  await expect(today.main.getByText(/Free$/)).toBeVisible();
  await page.unrouteAll();
  await openToday(page, 'edge');
  await expect(today.main.getByText('Check price')).toBeVisible();
  await expect(today.main.getByText(/\bfree\b/i)).toHaveCount(0);
  await page.unrouteAll();
  await page.route('**/api/household', (route) =>
    route.fulfill({ json: { steps: [], next: null } }),
  );
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, picks: [{ ...day.picks[0], verifiedToday: false }] } }),
  );
  await page.route('**/api/forecast**', (route) => route.fulfill({ json: [] }));
  await today.open();
  await today.openMenu('Splash morning');
  await expect(today.text('Check source')).toBeVisible();
  await expect(today.text('Verified today')).toHaveCount(0);
});

test('search says “Check price” for a missing price, in the colour of other text', async ({
  ahead,
  page,
}) => {
  const event = {
    title: 'Garden workshop',
    venue: 'Community centre',
    url: 'https://example.org/garden',
    start: '2026-07-11T14:00:00-04:00',
    end: '2026-07-11T15:15:00-04:00',
    minutes: 10,
    category: 'Crafts',
    interests: [],
    provider: 'Toronto recreation',
    audience: 'All ages',
    minAge: 0,
    maxAge: 120,
    verifiedToday: true,
    confidence: 'Verified',
  };
  await page.route('**/api/household', (route) =>
    route.fulfill({ json: { steps: [], next: null } }),
  );
  await page.route('**/api/forecast**', (route) =>
    route.fulfill({ json: [{ ...day, optionCount: 3 }] }),
  );
  await page.route('**/api/discovery**', (route) =>
    route.fulfill({
      json: {
        asOf: '2026-07-11T08:00:00-04:00',
        days: 7,
        travel: 'walk',
        travelLimit: 25,
        timeZone: 'America/Toronto',
        checkedCount: 3,
        events: [
          { ...event, title: 'Free workshop day', price: 0 },
          { ...event, title: 'Piano concert', price: null },
          { ...event, title: 'Pottery', price: 12 },
        ],
      },
    }),
  );
  await ahead.open();
  await ahead.button('Browse 3 outings').click();
  const card = (name: string) => page.getByRole('article', { name });
  await expect(card('Free workshop day').getByText('Free', { exact: true })).toBeVisible();
  const missing = card('Piano concert').getByText('Check price');
  const paid = card('Pottery').getByText('$12');
  await expect(missing).toBeVisible();
  const colour = await paid.evaluate((price) => getComputedStyle(price).color);
  await expect(missing).toHaveCSS('color', colour);
  await expect(card('Piano concert').getByText(/\bfree\b/i)).toHaveCount(0);
});
